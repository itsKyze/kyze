//! What shows at the top of the picture: floating frosted-glass pill/card
//! for warnings, frame-rate limiter bar, and shader-compilation progress.

use crate::canvas::Picture;
use crate::geometry::{Rect, Size};
use crate::glass::{clip_rounded_outer, draw_prop_text, fit_text, glass_card, glossy_bar, line_h, prop_width, wrap_px};
use crate::theme::{Rgb, Theme};
use crate::{Canvas, KeyHint, Limiter, count};

#[derive(Debug, Clone, PartialEq)]
pub enum Notice {
    /// Something hurts the frame rate, and what helps.
    Warning { headline: String, detail: String, keys: Vec<KeyHint> },
    /// What limits the frame rate, on one line.
    Limiter(Limiter),
    /// Work before or during play, with a glossy progress bar while its length is known.
    Progress { headline: String, detail: Option<String>, done: Option<(u64, u64)>, warning: Option<String> },
}

impl Notice {
    pub fn size(&self, most: f32) -> Size {
        let max_w = most.max(200.0);
        match self {
            Self::Warning { detail, keys, .. } => {
                let w = max_w.min(600.0);
                let mut h = 16.0 + line_h(1.04) + 10.0;
                h += wrap_px(detail, w - 36.0, 0.90, 3).len() as f32 * 22.0;
                if !keys.is_empty() {
                    h += 28.0;
                }
                Size::new(w, h + 16.0)
            }
            Self::Limiter(_) => Size::new(max_w.min(600.0), 46.0),
            Self::Progress { detail, warning, done, .. } => {
                let w = max_w.min(620.0);
                let mut h = 16.0 + line_h(1.04) + 10.0;
                if done.is_some_and(|(_, tot)| tot > 0) {
                    h += 22.0;
                }
                if let Some(d) = detail.as_deref().filter(|s| !s.is_empty()) {
                    h += wrap_px(d, w - 36.0, 0.90, 2).len() as f32 * 21.0 + 4.0;
                }
                if let Some(wn) = warning.as_deref().filter(|s| !s.is_empty()) {
                    h += wrap_px(wn, w - 36.0, 0.90, 2).len() as f32 * 21.0 + 4.0;
                }
                Size::new(w, h + 14.0)
            }
        }
    }

    pub fn draw(&self, t: &Theme, scale: f32, most: f32, opacity: u32) -> Picture {
        let size = self.size(most);
        let (w, h) = (size.width, size.height);
        let glass_a = (opacity.clamp(40, 100) as f32 / 100.0).max(0.84);
        let mut c = Canvas::panel(size, scale, t.bg.mix(Rgb::hex(0x060609), 0.35), opacity);

        let accent = match self {
            Self::Warning { .. } => t.warn,
            Self::Limiter(l) if l.urgent => t.warn,
            _ => t.accent,
        };

        glass_card(
            &mut c,
            Rect::new(0.0, 0.0, w, h),
            12.0,
            t.panel.mix(Rgb::hex(0xffffff), 0.05),
            t.bg.mix(Rgb::hex(0x000000), 0.22),
            t.line_strong.mix(accent, 0.22),
            Some(accent),
            0.18,
            glass_a,
        );

        match self {
            Self::Warning { headline, detail, keys } => {
                c.fill_rounded(Rect::new(16.0, 20.0, 9.0, 9.0), 4.5, t.warn, 1.0, true);
                draw_prop_text(&mut c, &fit_text(headline, w - 48.0, 1.04), 34.0, 14.0, t.warn, 1.04);
                let mut y = 16.0 + line_h(1.04) + 10.0;
                for line in wrap_px(detail, w - 36.0, 0.90, 3) {
                    draw_prop_text(&mut c, &line, 18.0, y, Rgb::hex(0xffffff), 0.90);
                    y += 22.0;
                }
                if !keys.is_empty() {
                    let mut x = 18.0;
                    for k in keys {
                        let txt = format!("{}  {}", k.keys.join("+"), k.action);
                        let pw = prop_width(&txt, 0.84) + 16.0;
                        glass_card(&mut c, Rect::new(x, y + 3.0, pw, 22.0), 6.0, t.surface.mix(Rgb::hex(0xffffff), 0.07), t.surface, t.line, None, 0.12, 0.96);
                        draw_prop_text(&mut c, &txt, x + 8.0, y + 6.0, t.fg, 0.84);
                        x += pw + 8.0;
                    }
                }
            }
            Self::Limiter(limit) => {
                c.fill_rounded(Rect::new(16.0, h * 0.5 - 4.0, 8.0, 8.0), 4.0, accent, 1.0, true);
                let mut line = limit.headline.clone();
                for part in [&limit.figure, &limit.tip].into_iter().flatten().filter(|s| !s.is_empty()) {
                    line.push_str("  •  ");
                    line.push_str(part);
                }
                let col = if limit.urgent { t.warn } else { Rgb::hex(0xffffff) };
                draw_prop_text(&mut c, &fit_text(&line, w - 48.0, 0.92), 32.0, (h - line_h(0.92)) * 0.5, col, 0.92);
            }
            Self::Progress { headline, detail, done, warning } => {
                let done = done.filter(|&(_, tot)| tot > 0).map(|(r, tot)| (r.min(tot), tot));
                c.fill_rounded(Rect::new(16.0, 20.0, 9.0, 9.0), 4.5, t.accent.mix(Rgb::hex(0xffffff), 0.20), 1.0, true);

                let badge_s = 0.88_f32;
                let badge_txt = done.map(|(r, tot)| {
                    let pct = ((r as f64 / tot as f64) * 100.0).round() as u64;
                    format!("{} / {}  {}%", count(r), count(tot), pct)
                });
                let badge_w = badge_txt.as_ref().map_or(0.0, |b| prop_width(b, badge_s) + 22.0);
                let head_max = w - 50.0 - if badge_w > 0.0 { badge_w + 12.0 } else { 0.0 };
                draw_prop_text(&mut c, &fit_text(headline, head_max, 1.04), 34.0, 14.0, Rgb::hex(0xffffff), 1.04);

                if let Some(bt) = badge_txt {
                    let br = Rect::new(w - 16.0 - badge_w, 12.0, badge_w, 26.0);
                    glass_card(
                        &mut c,
                        br,
                        13.0,
                        t.surface.mix(t.accent, 0.22),
                        t.surface.mix(t.accent, 0.08),
                        t.accent.mix(t.line, 0.32),
                        None,
                        0.12,
                        0.96,
                    );
                    draw_prop_text(
                        &mut c,
                        &bt,
                        br.x + (br.width - prop_width(&bt, badge_s)) * 0.5,
                        br.y + (br.height - line_h(badge_s)) * 0.5,
                        t.accent.mix(Rgb::hex(0xffffff), 0.32),
                        badge_s,
                    );
                }

                let mut y = 16.0 + line_h(1.04) + 10.0;
                if let Some((r, tot)) = done {
                    glossy_bar(
                        &mut c,
                        Rect::new(18.0, y, w - 36.0, 11.0),
                        r as f32 / tot as f32,
                        t.surface.mix(Rgb::hex(0x000000), 0.30),
                        t.accent,
                    );
                    y += 22.0;
                }
                if let Some(d) = detail.as_deref().filter(|s| !s.is_empty()) {
                    for line in wrap_px(d, w - 36.0, 0.90, 2) {
                        draw_prop_text(&mut c, &line, 18.0, y, t.fg.mix(t.muted, 0.16), 0.90);
                        y += 21.0;
                    }
                    y += 4.0;
                }
                if let Some(wn) = warning.as_deref().filter(|s| !s.is_empty()) {
                    for line in wrap_px(wn, w - 36.0, 0.90, 2) {
                        draw_prop_text(&mut c, &line, 18.0, y, t.warn, 0.90);
                        y += 21.0;
                    }
                }
            }
        }

        clip_rounded_outer(&mut c, 12.0, t.line_strong.mix(accent, 0.20), Some(accent));
        c.finish()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn notices_fit_their_room_and_say_the_counts() {
        let warning = Notice::Warning {
            headline: "VRAM nearly full".into(),
            detail: "FPS drops, stutters and blurry textures are likely. Lower the texture quality.".into(),
            keys: vec![KeyHint { keys: vec!["F11".into()], action: "Dismiss".into() }],
        };
        let limiter = Notice::Limiter(Limiter {
            headline: "GPU is the limit".into(), figure: Some("97% busy".into()), tip: Some("Lower the upscaling mode ".repeat(9)), urgent: false,
        });
        let progress = |done| Notice::Progress {
            headline: "Loading shaders from the cache".into(), detail: Some("The game's menu opens when this is done.".into()),
            done, warning: Some("Low on free RAM".into()),
        };
        for n in [warning, limiter, progress(None), progress(Some((51_204, 101_679))), progress(Some((u64::MAX, 1)))] {
            for most in [200.0, 400.0, 1280.0] {
                let size = n.size(most);
                assert!(size.width <= most, "{n:?}");
                let p = n.draw(&Theme::EMBER, 0.75, most, 100);
                assert_eq!(p.width, (size.width * 0.75).round() as u32);
            }
        }
    }
}
