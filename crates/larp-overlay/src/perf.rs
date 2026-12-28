//! The F9 performance overlay: modern frosted-glass telemetry card with a
//! bold FPS hero header, glossy frametime bar well, large crisp metric rows,
//! and a stacked VRAM glass card matching F10 and the top shader banner.

use crate::canvas::Picture;
use crate::geometry::{Rect, Size};
use crate::glass::{clip_rounded_outer, draw_prop_text, fit_text, glass_card, glossy_bar, line_h, prop_width};
use crate::theme::{Rgb, Theme};
use crate::{Canvas, Vram, count};

const W: f32 = 408.0;
const PAD: f32 = 14.0;
const GRAPH: usize = 96;
const ROW_H: f32 = 24.0;
const LABEL_S: f32 = 0.92;
const VALUE_S: f32 = 0.94;

#[derive(Debug, Clone, PartialEq, Default)]
pub struct PerfView {
    /// The PC's date and time, to see when a moment was against the log's lines.
    pub clock: String,
    /// The title's own frames a second, over the last second.
    pub fps: Option<f32>,
    pub frame_ms: Option<f32>,
    /// The last frames' times in milliseconds, oldest first.
    pub frames_ms: Vec<f32>,
    /// What reaches the screen while frame generation runs.
    pub frame_generation: Option<FrameGeneration>,
    /// The size rendered at and the size put out.
    pub render: Option<([u32; 2], [u32; 2])>,
    pub lows: Option<Lows>,
    /// Everything else; `None` draws the compact panel.
    pub full: Option<Box<Full>>,
}

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Lows {
    pub one_percent_ms: f32,
    pub tenth_percent_ms: f32,
    pub longest_ms: f32,
}

#[derive(Debug, Clone, PartialEq)]
pub struct FrameGeneration {
    pub backend: String,
    pub ratio: f32,
    pub fps: f32,
}

#[derive(Debug, Clone, PartialEq, Default)]
pub struct Full {
    pub gpu_percent: Option<f32>,
    pub copied_mb: Option<f32>,
    pub cpu: Option<Cpu>,
    pub ram: u64,
    pub vram: Option<Vram>,
    pub shared: Option<(u64, u64)>,
    pub frame_warp: Option<FrameWarp>,
    pub pipelines: Pipelines,
}

#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Cpu {
    pub own: f32,
    pub pc: f32,
    pub busiest_thread: Option<f32>,
}

#[derive(Debug, Clone, PartialEq)]
pub enum FrameWarp {
    Active { input_age_ms: f32, gpu_ms: f32, degrees: f32 },
    Note { text: String, problem: bool },
}

#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Pipelines {
    pub ready: u64,
    pub making: u64,
    pub queued: u64,
}

fn gb(bytes: u64) -> f64 {
    bytes as f64 / f64::from(1u32 << 30)
}

fn size_str(bytes: u64) -> String {
    if bytes >= 1 << 30 { format!("{:.1} GB", gb(bytes)) } else { format!("{} MB", bytes >> 20) }
}

fn rate_and_time(ms: f32) -> String {
    let time = if ms < 99.95 { format!("{ms:.1}") } else { format!("{ms:.0}") };
    format!("{:.0} fps  {time} ms", 1000.0 / ms.max(0.001))
}

fn metric_row(c: &mut Canvas, y: f32, label: &str, value: &str, val_col: Rgb, label_col: Rgb) {
    draw_prop_text(c, label, PAD + 6.0, y, label_col, LABEL_S);
    let vw = prop_width(value, VALUE_S);
    draw_prop_text(c, value, W - PAD - 6.0 - vw, y, val_col, VALUE_S);
}

impl PerfView {
    pub fn size(&self) -> Size {
        let mut h = PAD + 66.0; // hero FPS card
        h += ROW_H; // clock
        if self.render.is_some() {
            h += ROW_H;
        }
        let Some(full) = &self.full else {
            return Size::new(W, h + ROW_H + PAD);
        };
        h += 58.0; // frametime graph well
        h += 3.0 * ROW_H; // 1%, 0.1%, longest
        if full.gpu_percent.is_some() { h += ROW_H; }
        if full.cpu.is_some() { h += 2.0 * ROW_H; }
        h += ROW_H + 4.0; // RAM
        if let Some(v) = &full.vram {
            h += 54.0 + 18.0 + v.pools.len() as f32 * 25.0;
        }
        if full.shared.is_some() { h += ROW_H; }
        match &full.frame_warp {
            Some(FrameWarp::Active { .. }) => h += 2.0 * ROW_H,
            Some(FrameWarp::Note { .. }) => h += ROW_H,
            None => {}
        }
        h += ROW_H + 4.0; // pipelines
        if full.pipelines.making + full.pipelines.queued > 0 {
            h += 30.0;
        }
        Size::new(W, h + PAD)
    }

    pub fn draw(&self, t: &Theme, scale: f32, opacity: u32) -> Picture {
        let size = self.size();
        let h = size.height;
        let glass_a = (opacity.clamp(40, 100) as f32 / 100.0).max(0.84);
        let label_col = t.fg.mix(t.muted, 0.45);
        let mut c = Canvas::panel(size, scale, t.bg.mix(Rgb::hex(0x060609), 0.35), opacity);

        glass_card(
            &mut c,
            Rect::new(0.0, 0.0, W, h),
            12.0,
            t.panel.mix(Rgb::hex(0xffffff), 0.05),
            t.bg.mix(Rgb::hex(0x000000), 0.25),
            t.line_strong.mix(Rgb::hex(0xffffff), 0.08),
            Some(t.accent),
            0.16,
            glass_a,
        );

        // Hero FPS Header Card
        let hero_r = Rect::new(PAD, PAD, W - PAD * 2.0, 56.0);
        glass_card(
            &mut c,
            hero_r,
            10.0,
            t.surface.mix(t.accent, 0.20),
            t.surface.mix(Rgb::hex(0x000000), 0.14),
            t.accent.mix(t.line, 0.42),
            Some(t.accent),
            0.18,
            0.96,
        );
        let fps = self.fps.filter(|f| f.is_finite());
        let rate = fps.map_or_else(|| "-".to_owned(), |f| format!("{:.0}", f.min(99999.0)));
        let fps_s = 1.85_f32;
        draw_prop_text(&mut c, &rate, hero_r.x + 14.0, hero_r.y + (hero_r.height - line_h(fps_s)) * 0.5, Rgb::hex(0xffffff), fps_s);
        let mut rx = hero_r.x + 18.0 + prop_width(&rate, fps_s);
        if let Some(fg) = &self.frame_generation {
            let fg_txt = format!("({:.0})", fg.fps.min(9999.0));
            let fw = prop_width(&fg_txt, 0.90) + 14.0;
            let fr = Rect::new(rx, hero_r.y + 16.0, fw, 24.0);
            glass_card(&mut c, fr, 12.0, t.bg.mix(t.ok, 0.22), t.bg.mix(t.ok, 0.10), t.ok.mix(t.line, 0.35), None, 0.10, 0.96);
            draw_prop_text(&mut c, &fg_txt, fr.x + 7.0, fr.y + (24.0 - line_h(0.90)) * 0.5, t.ok, 0.90);
            rx += fw + 8.0;
        }
        draw_prop_text(&mut c, "FPS", rx + 2.0, hero_r.y + 24.0, label_col, 0.88);

        if let Some(ms) = self.frame_ms.filter(|ms| ms.is_finite()) {
            let ms_txt = format!("{ms:.1} ms");
            let ms_s = 0.92_f32;
            let mw = prop_width(&ms_txt, ms_s) + 18.0;
            let mr = Rect::new(hero_r.right() - 12.0 - mw, hero_r.y + 15.0, mw, 26.0);
            glass_card(&mut c, mr, 13.0, t.bg.mix(Rgb::hex(0xffffff), 0.05), t.bg, t.line.mix(Rgb::hex(0xffffff), 0.10), None, 0.12, 0.96);
            draw_prop_text(&mut c, &ms_txt, mr.x + 9.0, mr.y + (26.0 - line_h(ms_s)) * 0.5, t.accent.mix(Rgb::hex(0xffffff), 0.26), ms_s);
        }

        let mut y = hero_r.bottom() + 10.0;
        metric_row(&mut c, y, "TIME", &fit_text(&self.clock, 240.0, VALUE_S), Rgb::hex(0xffffff), label_col);
        y += ROW_H;
        if let Some(([rw, rh], [ow, oh])) = self.render {
            metric_row(&mut c, y, "RENDER", &format!("{rw}x{rh} > {ow}x{oh}"), t.accent.mix(Rgb::hex(0xffffff), 0.24), label_col);
            y += ROW_H;
        }

        let Some(full) = &self.full else {
            let txt = self.lows.map_or_else(|| "-".into(), |l| rate_and_time(l.one_percent_ms));
            metric_row(&mut c, y, "1% LOW", &txt, Rgb::hex(0xffffff), label_col);
            clip_rounded_outer(&mut c, 12.0, t.line_strong.mix(Rgb::hex(0xffffff), 0.10), Some(t.accent));
            return c.finish();
        };

        // Frametime Graph Glass Well
        let well = Rect::new(PAD, y + 2.0, W - PAD * 2.0, 48.0);
        glass_card(&mut c, well, 8.0, t.bg.mix(Rgb::hex(0x000000), 0.30), t.bg.mix(Rgb::hex(0x000000), 0.18), t.line.mix(Rgb::hex(0xffffff), 0.08), None, 0.08, 0.96);
        let frames = &self.frames_ms[self.frames_ms.len().saturating_sub(GRAPH)..];
        if !frames.is_empty() {
            let mut sorted = frames.to_vec();
            sorted.sort_by(f32::total_cmp);
            let median = sorted.get(sorted.len() / 2).copied().unwrap_or(0.0);
            let top = frames.iter().copied().filter(|ms| ms.is_finite()).fold(1000.0 / 30.0, f32::max);
            let inner_w = well.width - 12.0;
            let slot_w = inner_w / GRAPH as f32;
            let start_x = well.right() - 6.0 - frames.len() as f32 * slot_w;
            for (idx, &ms) in frames.iter().enumerate() {
                let frac = (ms / top).clamp(0.0, 1.0);
                let bh = (frac * (well.height - 10.0)).max(2.0);
                let col = if ms > 1.5 * median { t.warn } else { t.accent };
                let bx = start_x + idx as f32 * slot_w;
                c.fill_rounded(Rect::new(bx, well.bottom() - 5.0 - bh, (slot_w - 0.8).max(1.4), bh), 1.0, col, 0.94, true);
            }
        }
        y = well.bottom() + 10.0;

        let low_val = |m: Option<f32>| m.map_or_else(|| "-".into(), rate_and_time);
        metric_row(&mut c, y, "1% LOW", &low_val(self.lows.map(|l| l.one_percent_ms)), Rgb::hex(0xffffff), label_col); y += ROW_H;
        metric_row(&mut c, y, "0.1% LOW", &low_val(self.lows.map(|l| l.tenth_percent_ms)), Rgb::hex(0xffffff), label_col); y += ROW_H;
        metric_row(&mut c, y, "LONGEST", &low_val(self.lows.map(|l| l.longest_ms)), t.fg.mix(t.muted, 0.25), label_col); y += ROW_H;

        if let Some(busy) = full.gpu_percent {
            let copied = full.copied_mb.map_or_else(String::new, |mb| format!("  {mb:.0} MB/f"));
            metric_row(&mut c, y, "GPU", &format!("{busy:.0}%{copied}"), t.accent.mix(Rgb::hex(0xffffff), 0.26), label_col);
            y += ROW_H;
        }
        if let Some(cpu) = full.cpu {
            let pc_col = if cpu.pc >= 90.0 { t.warn } else { t.accent.mix(Rgb::hex(0xffffff), 0.26) };
            metric_row(&mut c, y, "CPU", &format!("{:.0}%  PC {:.0}%", cpu.own, cpu.pc), pc_col, label_col);
            y += ROW_H;
            let (bt_txt, bt_col) = match cpu.busiest_thread {
                Some(b) => (format!("{b:.0}%"), if b >= 90.0 { t.warn } else { Rgb::hex(0xffffff) }),
                None => ("-".into(), t.muted),
            };
            metric_row(&mut c, y, "BUSIEST", &bt_txt, bt_col, label_col);
            y += ROW_H;
        }
        metric_row(&mut c, y, "RAM", &format!("{:.1} GB", gb(full.ram)), Rgb::hex(0xffffff), label_col);
        y += ROW_H + 4.0;

        if let Some(v) = &full.vram {
            let vcard_h = 52.0 + v.pools.len() as f32 * 25.0 + 10.0;
            let vc = Rect::new(PAD, y, W - PAD * 2.0, vcard_h);
            glass_card(&mut c, vc, 10.0, t.surface.mix(Rgb::hex(0xffffff), 0.04), t.bg.mix(Rgb::hex(0x000000), 0.16), t.line.mix(Rgb::hex(0xffffff), 0.10), None, 0.10, 0.95);

            let v_col = if v.used > v.budget { t.warn } else { Rgb::hex(0xffffff) };
            let used_s = format!("{:.1} / {:.1} GB", gb(v.used), gb(v.budget));
            draw_prop_text(&mut c, "VRAM", vc.x + 12.0, vc.y + 9.0, label_col, LABEL_S);
            draw_prop_text(&mut c, &used_s, vc.right() - 12.0 - prop_width(&used_s, VALUE_S), vc.y + 8.0, v_col, VALUE_S);

            let bar_r = Rect::new(vc.x + 12.0, vc.y + 32.0, vc.width - 24.0, 9.0);
            let scale_b = v.budget.max(v.used).max(1) as f32;
            glossy_bar(&mut c, bar_r, v.used as f32 / scale_b, t.bg.mix(Rgb::hex(0x000000), 0.35), if v.used > v.budget { t.warn } else { t.accent });
            let mark_x = bar_r.x + (v.budget as f32 / scale_b).clamp(0.0, 1.0) * (bar_r.width - 1.5);
            c.fill(Rect::new(mark_x, bar_r.y - 2.0, 1.5, bar_r.height + 4.0), Rgb::hex(0xffffff));

            let mut py = vc.y + 50.0;
            let ps = 0.88_f32;
            for p in &v.pools {
                c.fill_rounded(Rect::new(vc.x + 12.0, py + 5.0, 7.0, 7.0), 3.5, p.colour, 1.0, true);
                let nm = fit_text(&p.name, vc.width - 116.0, ps);
                draw_prop_text(&mut c, &nm, vc.x + 26.0, py, p.colour.mix(Rgb::hex(0xffffff), 0.22), ps);
                let sz = size_str(p.bytes);
                draw_prop_text(&mut c, &sz, vc.right() - 12.0 - prop_width(&sz, ps), py, Rgb::hex(0xffffff), ps);
                py += 25.0;
            }
            y = vc.bottom() + 10.0;
        }

        if let Some((used, budget)) = full.shared {
            metric_row(&mut c, y, "SHARED", &format!("{:.1} / {:.1} GB", gb(used), gb(budget)), if used > budget { t.warn } else { Rgb::hex(0xffffff) }, label_col);
            y += ROW_H;
        }
        match &full.frame_warp {
            Some(FrameWarp::Active { input_age_ms, gpu_ms, degrees }) => {
                metric_row(&mut c, y, "INPUT AGE", &format!("{input_age_ms:.1} ms"), Rgb::hex(0xffffff), label_col); y += ROW_H;
                metric_row(&mut c, y, "WARP GPU", &format!("{gpu_ms:.2} ms  {degrees:.1} deg"), Rgb::hex(0xffffff), label_col); y += ROW_H;
            }
            Some(FrameWarp::Note { text, problem }) => {
                metric_row(&mut c, y, "WARP", &fit_text(text, 220.0, VALUE_S), if *problem { t.warn } else { t.fg }, label_col);
                y += ROW_H;
            }
            None => {}
        }

        metric_row(&mut c, y, "PIPELINES", &count(full.pipelines.ready), t.accent.mix(Rgb::hex(0xffffff), 0.26), label_col);
        y += ROW_H + 4.0;
        let Pipelines { making, queued, .. } = full.pipelines;
        if making + queued > 0 {
            let pr = Rect::new(PAD, y, W - PAD * 2.0, 28.0);
            glass_card(&mut c, pr, 7.0, t.bg.mix(t.warn, 0.18), t.bg.mix(t.warn, 0.08), t.warn.mix(t.line, 0.35), None, 0.10, 0.96);
            let txt = format!("COMPILING  {making} NOW  •  {} QUEUED", count(queued));
            let cs = 0.86_f32;
            draw_prop_text(&mut c, &txt, pr.x + (pr.width - prop_width(&txt, cs)) * 0.5, pr.y + (28.0 - line_h(cs)) * 0.5, t.warn, cs);
        }

        clip_rounded_outer(&mut c, 12.0, t.line_strong.mix(Rgb::hex(0xffffff), 0.10), Some(t.accent));
        c.finish()
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::{Pool, Rgb};

    #[test]
    fn extremes_are_drawn_at_the_size_they_say() {
        let long = "A very long name ".repeat(20);
        let v = PerfView {
            clock: long.clone(), fps: Some(f32::MAX), frame_ms: Some(f32::INFINITY),
            frame_generation: Some(FrameGeneration { backend: long.clone(), ratio: 4.0, fps: 9999.0 }),
            render: Some(([u32::MAX; 2], [u32::MAX; 2])),
            lows: Some(Lows { one_percent_ms: 0.0, tenth_percent_ms: f32::NAN, longest_ms: f32::MAX }),
            frames_ms: vec![5.0, f32::MAX, 500.0, f32::NAN, -1.0, f32::INFINITY],
            full: Some(Box::new(Full {
                gpu_percent: Some(f32::NAN), ram: u64::MAX,
                vram: Some(Vram { used: u64::MAX, target: Some(1), budget: 0, pools: vec![Pool { name: long.clone(), colour: Rgb::hex(0), bytes: u64::MAX }; 3] }),
                shared: Some((u64::MAX, 0)),
                frame_warp: Some(FrameWarp::Note { text: long, problem: true }),
                pipelines: Pipelines { ready: u64::MAX, making: 1, queued: 1 },
                ..Full::default()
            })),
        };
        for v in [v, PerfView::default()] {
            let (size, p) = (v.size(), v.draw(&Theme::EMBER, 0.75, 100));
            assert_eq!((p.width, p.height), ((size.width * 0.75).round() as u32, (size.height * 0.75).round() as u32));
        }
    }
}
