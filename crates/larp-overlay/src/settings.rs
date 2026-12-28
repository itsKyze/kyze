//! The F10 settings: modern frosted-glass two-column dashboard styled in
//! KYZE dark obsidian + violet (#A855F7) with proportional typography, glossy
//! rounded controls, and zero-clipping pill badges.

use crate::canvas::Picture;
use crate::geometry::{Point, Rect, Size};
use crate::glass::{clip_rounded_outer, draw_prop_text, fit_text, glass_card, line_h, prop_width, wrap_px};
use crate::theme::{Rgb, Theme};
use crate::Canvas;

/// Options shown at once; the list scrolls past them.
pub const VISIBLE: usize = 14;

/// Spacious glass panel dimensions in design units.
const W: f32 = 1040.0;
const H: f32 = 608.0;
pub const SIZE: Size = Size::new(W, H);

const PAD: f32 = 18.0;
const HEADER_H: f32 = 58.0;
const SUB_H: f32 = 30.0;
const BODY_Y: f32 = HEADER_H + SUB_H + 8.0;
const BODY_H: f32 = H - BODY_Y - PAD;

const LEFT_X: f32 = PAD;
const LEFT_W: f32 = 696.0;
const RIGHT_X: f32 = LEFT_X + LEFT_W + 14.0;
const RIGHT_W: f32 = W - RIGHT_X - PAD;

const ROW_PAD_X: f32 = 12.0;
const ROW_PAD_Y: f32 = 10.0;
const ROW_H: f32 = 34.0;
const LIST_Y: f32 = BODY_Y + ROW_PAD_Y;

/// Right-aligned stepper & badge columns inside the left glass card.
const PILL_W: f32 = 108.0;
const PILL_X: f32 = LEFT_X + LEFT_W - ROW_PAD_X - PILL_W - 8.0;
const STEP_W: f32 = 258.0;
const STEP_X: f32 = PILL_X - 10.0 - STEP_W;

#[derive(Debug, Clone, PartialEq, Default)]
pub struct SettingsView {
    pub tabs: Vec<String>,
    pub tab: usize,
    /// What the page has in it.
    pub note: String,
    pub rows: Vec<Setting>,
    /// The index in `rows` of the selected setting.
    pub selected: usize,
    /// The first row shown.
    pub top: usize,
    /// The selected setting: what it does, and when a change of it takes effect.
    pub about: String,
    pub effect: Tag,
    /// What just happened, or how the setting stands.
    pub status: Status,
    pub hints: String,
}

#[derive(Debug, Clone, PartialEq)]
pub struct Setting {
    pub label: String,
    pub value: String,
    pub control: Control,
    /// "now", "next start", "now, resets".
    pub when: Tag,
}

/// A short note; a warning is in the warning's colour.
#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct Tag {
    pub text: String,
    pub warn: bool,
}

impl Tag {
    pub fn new(text: impl Into<String>, warn: bool) -> Self {
        Self { text: text.into(), warn }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Control {
    /// A value with others before and after it.
    Step,
    /// A key binding or a button.
    Press,
    /// Waiting for the key to bind.
    Listening,
    /// Shown, not changeable here.
    Fixed,
}

#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct Status {
    pub text: String,
    /// Something went wrong.
    pub problem: bool,
}

/// What the pointer is on. Rows are indices in [`SettingsView::rows`].
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Target {
    Tab(usize),
    /// A setting's row, beside its value.
    Row(usize),
    /// The left half of its value, and the right half.
    Previous(usize),
    Next(usize),
    /// A key binding or a button.
    Press(usize),
}

fn tab_rects(tabs: &[String]) -> Vec<Rect> {
    let mut out = Vec::with_capacity(tabs.len());
    let mut x = 230.0;
    for name in tabs {
        let w = (prop_width(name, 0.90) + 34.0).max(94.0);
        out.push(Rect::new(x, 14.0, w, 30.0));
        x += w + 8.0;
    }
    out
}

impl SettingsView {
    pub fn draw(&self, t: &Theme, scale: f32, opacity: u32) -> Picture {
        let glass_a = (opacity.clamp(40, 100) as f32 / 100.0).max(0.76);
        let mut c = Canvas::panel(SIZE, scale, t.bg.mix(Rgb::hex(0x060609), 0.35), opacity);

        // Ambient frosted glass wash + subtle violet glow at top of panel
        glass_card(
            &mut c,
            Rect::new(0.0, 0.0, W, H),
            14.0,
            t.bg.mix(Rgb::hex(0xffffff), 0.05),
            t.bg.mix(Rgb::hex(0x000000), 0.25),
            t.line_strong,
            Some(t.accent),
            0.16,
            glass_a,
        );

        let body_s = 0.90_f32;
        let body_h = line_h(body_s);
        let small_s = 0.78_f32;
        let small_h = line_h(small_s);

        // Header divider (glass hairline)
        c.fill_rounded(Rect::new(0.0, 0.0, W, HEADER_H), 0.0, t.panel.mix(Rgb::hex(0xffffff), 0.02), 0.45, false);
        c.fill(Rect::new(PAD, HEADER_H, W - PAD * 2.0, 1.0), t.line.mix(Rgb::hex(0xffffff), 0.08));

        // KYZE Brand Glass Pill
        let brand_r = Rect::new(PAD, 14.0, 68.0, 30.0);
        glass_card(
            &mut c,
            brand_r,
            8.0,
            t.accent.mix(Rgb::hex(0xffffff), 0.16),
            t.accent.mix(Rgb::hex(0x000000), 0.12),
            t.accent.mix(Rgb::hex(0xffffff), 0.30),
            None,
            0.30,
            1.0,
        );
        let bw = prop_width("KYZE", 0.90);
        draw_prop_text(&mut c, "KYZE", brand_r.x + (brand_r.width - bw) * 0.5, brand_r.y + (30.0 - body_h) * 0.5, Rgb::hex(0xffffff), 0.90);

        // SETTINGS Heading
        draw_prop_text(&mut c, "SETTINGS", 98.0, (HEADER_H - line_h(0.98)) * 0.5, t.fg, 0.98);

        // Header Pill Tabs
        for (i, r) in tab_rects(&self.tabs).into_iter().enumerate() {
            let active = i == self.tab;
            if active {
                glass_card(
                    &mut c,
                    r,
                    15.0,
                    t.accent.mix(Rgb::hex(0xffffff), 0.14),
                    t.accent.mix(Rgb::hex(0x000000), 0.10),
                    t.accent.mix(Rgb::hex(0xffffff), 0.28),
                    None,
                    0.28,
                    1.0,
                );
                let tw = prop_width(&self.tabs[i], body_s);
                draw_prop_text(&mut c, &self.tabs[i], r.x + (r.width - tw) * 0.5, r.y + (r.height - body_h) * 0.5, Rgb::hex(0xffffff), body_s);
            } else {
                glass_card(
                    &mut c,
                    r,
                    15.0,
                    t.surface.mix(Rgb::hex(0xffffff), 0.05),
                    t.surface,
                    t.line.mix(Rgb::hex(0xffffff), 0.06),
                    None,
                    0.10,
                    0.85,
                );
                let tw = prop_width(&self.tabs[i], body_s);
                draw_prop_text(&mut c, &self.tabs[i], r.x + (r.width - tw) * 0.5, r.y + (r.height - body_h) * 0.5, t.muted, body_s);
            }
        }

        // Right-aligned counter glass pill
        let count_txt = format!("{} / {}", (self.selected + 1).min(self.rows.len()), self.rows.len());
        let cw = (prop_width(&count_txt, small_s) + 28.0).max(74.0);
        let count_r = Rect::new(W - PAD - cw, 15.0, cw, 28.0);
        glass_card(
            &mut c,
            count_r,
            14.0,
            t.surface.mix(Rgb::hex(0xffffff), 0.05),
            t.surface,
            t.line.mix(Rgb::hex(0xffffff), 0.08),
            None,
            0.12,
            0.90,
        );
        draw_prop_text(
            &mut c,
            &count_txt,
            count_r.x + (cw - prop_width(&count_txt, small_s)) * 0.5,
            count_r.y + (28.0 - small_h) * 0.5,
            t.fg,
            small_s,
        );

        // Sub-header note with glowing violet accent tick
        c.fill_rounded(Rect::new(PAD, HEADER_H + 10.0, 3.0, 14.0), 1.5, t.accent, 1.0, true);
        draw_prop_text(&mut c, &fit_text(&self.note, W - PAD * 2.0 - 20.0, 0.84), PAD + 11.0, HEADER_H + 9.0, t.muted, 0.84);

        // Left Glass Card (Main Settings List)
        let left_card = Rect::new(LEFT_X, BODY_Y, LEFT_W, BODY_H);
        glass_card(
            &mut c,
            left_card,
            12.0,
            t.panel.mix(Rgb::hex(0xffffff), 0.04),
            t.panel.mix(Rgb::hex(0x000000), 0.16),
            t.line.mix(Rgb::hex(0xffffff), 0.08),
            None,
            0.14,
            0.92,
        );

        for slot in 0..VISIBLE {
            let i = self.top + slot;
            let Some(s) = self.rows.get(i) else { continue };
            let ry = LIST_Y + slot as f32 * ROW_H;
            let selected = i == self.selected;
            let row_rect = Rect::new(LEFT_X + ROW_PAD_X, ry + 1.5, LEFT_W - ROW_PAD_X * 2.0, ROW_H - 3.0);

            if selected {
                glass_card(
                    &mut c,
                    row_rect,
                    8.0,
                    t.surface.mix(t.accent, 0.30),
                    t.surface.mix(t.accent, 0.16),
                    t.accent.mix(Rgb::hex(0xffffff), 0.18),
                    Some(t.accent),
                    0.22,
                    0.96,
                );
                c.fill_rounded(Rect::new(row_rect.x + 2.5, row_rect.y + 6.0, 3.0, row_rect.height - 12.0), 1.5, t.accent.mix(Rgb::hex(0xffffff), 0.20), 1.0, true);
            } else if slot % 2 == 1 {
                c.fill_rounded(row_rect, 6.0, Rgb::hex(0xffffff), 0.025, true);
            }

            // Modified indicator dot
            if !s.value.starts_with("default") {
                c.fill_rounded(Rect::new(row_rect.x + 12.0, ry + ROW_H * 0.5 - 2.5, 5.0, 5.0), 2.5, t.accent.mix(Rgb::hex(0xffffff), 0.15), 1.0, true);
            }

            // Label (generous pixel budget -> no awkward truncation)
            let label_max_w = (STEP_X - (row_rect.x + 24.0)) - 10.0;
            let label = fit_text(&s.label, label_max_w, body_s);
            draw_prop_text(
                &mut c,
                &label,
                row_rect.x + 24.0,
                ry + (ROW_H - body_h) * 0.5,
                if selected { Rgb::hex(0xffffff) } else { t.fg.mix(t.muted, 0.14) },
                body_s,
            );

            // Glass Stepper Box (<  value  >)
            let step_r = Rect::new(STEP_X, ry + 4.0, STEP_W, ROW_H - 8.0);
            glass_card(
                &mut c,
                step_r,
                7.0,
                if selected { t.bg.mix(Rgb::hex(0xffffff), 0.04) } else { t.surface.mix(Rgb::hex(0xffffff), 0.03) },
                t.bg.mix(Rgb::hex(0x000000), 0.10),
                if selected { t.accent.mix(Rgb::hex(0xffffff), 0.20) } else { t.line.mix(Rgb::hex(0xffffff), 0.07) },
                None,
                if selected { 0.18 } else { 0.07 },
                0.96,
            );

            if s.control == Control::Step {
                let arrow_col = if selected { t.accent.mix(Rgb::hex(0xffffff), 0.25) } else { t.subtle };
                draw_prop_text(&mut c, "<", step_r.x + 9.0, step_r.y + (step_r.height - body_h) * 0.5, arrow_col, body_s);
                draw_prop_text(&mut c, ">", step_r.right() - 16.0, step_r.y + (step_r.height - body_h) * 0.5, arrow_col, body_s);
            }

            let val_max_w = step_r.width - 36.0;
            let val_text = fit_text(&s.value, val_max_w, body_s);
            let val_col = match s.control {
                Control::Listening => t.warn,
                Control::Fixed => t.muted,
                _ if selected => Rgb::hex(0xffffff),
                _ => t.accent.mix(Rgb::hex(0xffffff), 0.18),
            };
            let vx = step_r.x + (step_r.width - prop_width(&val_text, body_s)) * 0.5;
            draw_prop_text(&mut c, &val_text, vx, step_r.y + (step_r.height - body_h) * 0.5, val_col, body_s);

            // When Status Pill (now / next start / now, resets)
            if !s.when.text.is_empty() {
                let tag_col = if s.when.warn { t.warn } else { t.ok };
                let pill_r = Rect::new(PILL_X, ry + 6.0, PILL_W, ROW_H - 12.0);
                glass_card(
                    &mut c,
                    pill_r,
                    11.0,
                    t.bg.mix(tag_col, 0.20),
                    t.bg.mix(tag_col, 0.10),
                    tag_col.mix(t.line, 0.38),
                    None,
                    0.10,
                    0.96,
                );
                let tag_txt = fit_text(&s.when.text, pill_r.width - 14.0, small_s);
                let tx = pill_r.x + (pill_r.width - prop_width(&tag_txt, small_s)) * 0.5;
                draw_prop_text(&mut c, &tag_txt, tx, pill_r.y + (pill_r.height - small_h) * 0.5, tag_col, small_s);
            }
        }

        // Scrollbar inside right edge of Left Card
        if self.rows.len() > VISIBLE {
            let track_x = left_card.right() - 6.0;
            let track_y = LIST_Y + 4.0;
            let track_h = VISIBLE as f32 * ROW_H - 8.0;
            c.fill_rounded(Rect::new(track_x, track_y, 3.0, track_h), 1.5, Rgb::hex(0xffffff), 0.08, true);
            let frac = VISIBLE as f32 / self.rows.len() as f32;
            let thumb_h = (track_h * frac).max(26.0);
            let max_top = self.top_most().max(1) as f32;
            let thumb_y = track_y + (self.top as f32 / max_top) * (track_h - thumb_h);
            c.fill_rounded(Rect::new(track_x, thumb_y, 3.0, thumb_h), 1.5, t.accent, 1.0, true);
        }

        // Right Sidebar: 3 stacked frosted-glass cards
        let help_card = Rect::new(RIGHT_X, BODY_Y, RIGHT_W, 236.0);
        glass_card(
            &mut c,
            help_card,
            12.0,
            t.panel.mix(Rgb::hex(0xffffff), 0.045),
            t.panel.mix(Rgb::hex(0x000000), 0.14),
            t.line.mix(Rgb::hex(0xffffff), 0.09),
            Some(t.accent),
            0.16,
            0.92,
        );
        let sel_label = self.rows.get(self.selected).map(|r| r.label.as_str()).unwrap_or("Setting");
        draw_prop_text(&mut c, &fit_text(sel_label, RIGHT_W - 28.0, 0.96), help_card.x + 16.0, help_card.y + 15.0, Rgb::hex(0xffffff), 0.96);
        c.fill(Rect::new(help_card.x + 16.0, help_card.y + 42.0, help_card.width - 32.0, 1.0), t.line.mix(Rgb::hex(0xffffff), 0.08));

        let mut ay = help_card.y + 52.0;
        for line in wrap_px(&self.about, RIGHT_W - 32.0, 0.78, 5) {
            draw_prop_text(&mut c, &line, help_card.x + 16.0, ay, t.muted, 0.78);
            ay += 19.0;
        }
        if !self.effect.text.is_empty() {
            let ecol = if self.effect.warn { t.warn } else { t.ok };
            let eff_lines = wrap_px(&self.effect.text, RIGHT_W - 52.0, 0.74, 4);
            let eh = (eff_lines.len().max(1) as f32 * 16.5 + 12.0).max(28.0);
            let er = Rect::new(help_card.x + 16.0, help_card.bottom() - eh - 12.0, help_card.width - 32.0, eh);
            glass_card(
                &mut c,
                er,
                8.0,
                t.bg.mix(ecol, 0.18),
                t.bg.mix(ecol, 0.08),
                ecol.mix(t.line, 0.35),
                None,
                0.12,
                0.96,
            );
            let mut ey = er.y + (er.height - eff_lines.len() as f32 * 16.5) * 0.5 + 1.0;
            for line in eff_lines {
                draw_prop_text(&mut c, &line, er.x + 12.0, ey, ecol, 0.74);
                ey += 16.5;
            }
        }

        // Middle Status Glass Card
        let status_y = help_card.bottom() + 12.0;
        let status_card = Rect::new(RIGHT_X, status_y, RIGHT_W, 88.0);
        glass_card(
            &mut c,
            status_card,
            12.0,
            t.panel.mix(Rgb::hex(0xffffff), 0.04),
            t.panel.mix(Rgb::hex(0x000000), 0.14),
            if self.status.problem { t.warn } else { t.line.mix(Rgb::hex(0xffffff), 0.08) },
            None,
            0.12,
            0.92,
        );
        draw_prop_text(&mut c, "STATUS", status_card.x + 16.0, status_card.y + 13.0, t.subtle, 0.72);
        let scol = if self.status.problem { t.warn } else { t.fg };
        let st_text = if self.status.text.trim().is_empty() { "Ready" } else { self.status.text.as_str() };
        let mut sy = status_card.y + 36.0;
        for line in wrap_px(st_text, RIGHT_W - 32.0, 0.82, 2) {
            draw_prop_text(&mut c, &line, status_card.x + 16.0, sy, scol, 0.82);
            sy += 19.0;
        }

        // Bottom Controls Glass Card
        let keys_y = status_card.bottom() + 12.0;
        let keys_h = (H - PAD) - keys_y;
        let keys_card = Rect::new(RIGHT_X, keys_y, RIGHT_W, keys_h.max(60.0));
        glass_card(
            &mut c,
            keys_card,
            12.0,
            t.panel.mix(Rgb::hex(0xffffff), 0.04),
            t.panel.mix(Rgb::hex(0x000000), 0.14),
            t.line.mix(Rgb::hex(0xffffff), 0.08),
            None,
            0.12,
            0.92,
        );
        draw_prop_text(&mut c, "CONTROLS", keys_card.x + 16.0, keys_card.y + 13.0, t.subtle, 0.72);
        let shortcuts = [
            ("Up / Down", "Navigate"),
            ("Left / Right", "Change"),
            ("Enter", "Apply"),
            ("Del", "Reset"),
            ("Esc", "Close"),
        ];
        let mut ky = keys_card.y + 34.0;
        for (k, d) in shortcuts {
            if ky + 15.0 > keys_card.bottom() - 6.0 {
                break;
            }
            // Key cap pill
            let kw = prop_width(k, 0.70) + 12.0;
            let kr = Rect::new(keys_card.x + 16.0, ky - 2.0, kw, 17.5);
            glass_card(&mut c, kr, 5.0, t.surface.mix(Rgb::hex(0xffffff), 0.07), t.surface, t.line.mix(Rgb::hex(0xffffff), 0.12), None, 0.14, 0.95);
            draw_prop_text(&mut c, k, kr.x + 6.0, ky + 1.0, t.accent.mix(Rgb::hex(0xffffff), 0.22), 0.70);
            draw_prop_text(&mut c, d, keys_card.right() - 16.0 - prop_width(d, 0.74), ky + 0.5, t.muted, 0.74);
            ky += 19.5;
        }

        // Seamless rounded outer glass border (no broken purple bar!)
        clip_rounded_outer(&mut c, 14.0, t.line_strong.mix(Rgb::hex(0xffffff), 0.10), Some(t.accent));
        c.finish()
    }

    /// What is at `at`, in design units from the panel's top left corner.
    pub fn target(&self, at: Point) -> Option<Target> {
        if !(0.0..SIZE.width).contains(&at.x) || !(0.0..SIZE.height).contains(&at.y) {
            return None;
        }
        if at.y <= HEADER_H {
            for (i, r) in tab_rects(&self.tabs).into_iter().enumerate() {
                if at.x >= r.x && at.x <= r.right() && at.y >= r.y && at.y <= r.bottom() {
                    return Some(Target::Tab(i));
                }
            }
            return None;
        }
        if at.x < LEFT_X + ROW_PAD_X || at.x > LEFT_X + LEFT_W - ROW_PAD_X {
            return None;
        }
        let line = ((at.y - LIST_Y) / ROW_H).floor();
        if !(0.0..VISIBLE as f32).contains(&line) {
            return None;
        }
        let i = self.top + line as usize;
        let s = self.rows.get(i)?;
        if at.x >= STEP_X && at.x <= STEP_X + STEP_W {
            return Some(match s.control {
                Control::Step if at.x < STEP_X + STEP_W * 0.5 => Target::Previous(i),
                Control::Step => Target::Next(i),
                Control::Press => Target::Press(i),
                Control::Listening | Control::Fixed => Target::Row(i),
            });
        }
        Some(Target::Row(i))
    }

    pub fn top_most(&self) -> usize {
        self.rows.len().saturating_sub(VISIBLE)
    }

    pub fn top_for(&self, row: usize) -> usize {
        self.top.min(row).max((row + 1).saturating_sub(VISIBLE)).min(self.top_most())
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn page() -> SettingsView {
        let one = |n: usize| Setting {
            label: format!("Option {n}"),
            value: "default (60)".into(),
            control: [Control::Step, Control::Press, Control::Fixed][n % 3],
            when: Tag::new("now", false),
        };
        SettingsView {
            tabs: ["Picture", "Untested", "Controls"].map(String::from).into(),
            rows: (0..30).map(one).collect(),
            about: "What it does. ".repeat(30),
            effect: Tag::new("Takes effect at once.", false),
            status: Status { text: "Ready".into(), problem: false },
            ..Default::default()
        }
    }

    #[test]
    fn the_pointer_finds_what_is_drawn_there() {
        let mut v = page();
        v.top = 3;
        let row_y = |slot: usize| LIST_Y + (slot as f32 + 0.5) * ROW_H;
        assert_eq!(v.target(Point::new(LEFT_X + 40.0, row_y(0))), Some(Target::Row(3)));
        assert_eq!(v.target(Point::new(STEP_X + 20.0, row_y(0))), Some(Target::Previous(3)));
        assert_eq!(v.target(Point::new(STEP_X + STEP_W - 20.0, row_y(0))), Some(Target::Next(3)));
        assert_eq!(v.target(Point::new(PILL_X + 10.0, row_y(0))), Some(Target::Row(3)));
        assert_eq!(v.target(Point::new(STEP_X + 30.0, row_y(1))), Some(Target::Press(4)));
        assert_eq!(v.target(Point::new(STEP_X + 30.0, row_y(2))), Some(Target::Row(5)));
        assert_eq!(v.target(Point::new(LEFT_X + 40.0, row_y(VISIBLE))), None);

        let tabs = tab_rects(&v.tabs);
        for (i, r) in tabs.iter().enumerate() {
            assert_eq!(v.target(Point::new(r.x + 10.0, r.y + 10.0)), Some(Target::Tab(i)));
        }
        assert_eq!(v.target(Point::new(-1.0, 100.0)), None);
        assert_eq!(v.target(Point::new(100.0, f32::NAN)), None);
        v.rows.truncate(4);
        assert_eq!(v.target(Point::new(LEFT_X + 40.0, row_y(1))), None);
    }

    #[test]
    fn every_row_can_be_brought_into_view_and_the_panel_keeps_its_size() {
        let mut v = page();
        assert_eq!(v.top_most(), 16);
        for i in (0..30).chain((0..30).rev()) {
            v.top = v.top_for(i);
            v.selected = i;
            assert!((v.top..v.top + VISIBLE).contains(&i) && v.top <= 16);
        }
        for v in [page(), SettingsView::default()] {
            let p = v.draw(&Theme::EMBER, 1.0, 100);
            assert_eq!((p.width as f32, p.height as f32), (SIZE.width, SIZE.height));
        }
    }

    #[test]
    fn a_warning_is_in_its_colour_and_only_then() {
        let t = Theme::EMBER;
        for warn in [false, true] {
            let mut v = page();
            v.rows[2].when = Tag::new("next start", warn);
            let pic = v.draw(&t, 1.0, 100);
            assert_eq!(pic.pixels.contains(&t.warn.0), warn);
        }
    }
}
