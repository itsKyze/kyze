//! Glassmorphism surface primitives, crisp TrueType font rendering (Cascadia Code
//! -> Cascadia Mono -> Consolas -> Courier New, with built-in bitmap fallback),
//! glossy rounded progress bars, and seamless card borders shared by F9, F10,
//! and the top shader-loading / warning notices.

use std::collections::HashMap;
use std::path::PathBuf;
use std::sync::{Mutex, OnceLock};

use fontdue::{Font, FontSettings, Metrics};

use crate::canvas::Canvas;
use crate::classic::{GLYPH, plain};
use crate::geometry::{Point, Rect};
use crate::theme::Rgb;

/// Cached system TrueType font (`Cascadia Code` -> `Cascadia Mono` -> `Consolas` -> `Courier New`).
fn system_font() -> Option<&'static Font> {
    static FONT: OnceLock<Option<Font>> = OnceLock::new();
    FONT.get_or_init(|| {
        let mut candidates: Vec<PathBuf> = Vec::new();
        if let Some(local) = std::env::var_os("LOCALAPPDATA") {
            let user_fonts = PathBuf::from(local).join("Microsoft\\Windows\\Fonts");
            candidates.push(user_fonts.join("CascadiaCode.ttf"));
            candidates.push(user_fonts.join("JetBrainsMono-Regular.ttf"));
            candidates.push(user_fonts.join("CascadiaMono.ttf"));
        }
        let win_fonts = std::env::var_os("WINDIR")
            .map(|w| PathBuf::from(w).join("Fonts"))
            .unwrap_or_else(|| PathBuf::from("C:\\Windows\\Fonts"));
        for name in [
            "CascadiaCode.ttf",
            "CascadiaMono.ttf",
            "consola.ttf",
            "cour.ttf",
        ] {
            candidates.push(win_fonts.join(name));
        }
        for path in candidates {
            if let Ok(bytes) = std::fs::read(&path) {
                if let Ok(font) = Font::from_bytes(bytes, FontSettings::default()) {
                    return Some(font);
                }
            }
        }
        None
    })
    .as_ref()
}

type GlyphCacheKey = (char, u32);
type CachedGlyph = (Metrics, Vec<u8>);

fn rasterize_cached(font: &Font, ch: char, px_tenths: u32) -> (Metrics, Vec<u8>) {
    static CACHE: OnceLock<Mutex<HashMap<GlyphCacheKey, CachedGlyph>>> = OnceLock::new();
    let cache = CACHE.get_or_init(|| Mutex::new(HashMap::new()));
    if let Ok(guard) = cache.lock() {
        if let Some(hit) = guard.get(&(ch, px_tenths)) {
            return hit.clone();
        }
    }
    let px = (px_tenths as f32 / 10.0).max(6.0);
    let out = font.rasterize(ch, px);
    if let Ok(mut guard) = cache.lock() {
        if guard.len() > 2048 {
            guard.clear();
        }
        guard.insert((ch, px_tenths), out.clone());
    }
    out
}

/// Logical font size in design units — sized larger for razor-sharp
/// readability across 720p / 936p / 1080p / 1440p overlays.
fn font_px(scale: f32) -> f32 {
    (18.0 * scale).max(12.0)
}

/// Draw a filled rounded rectangle with a subtle vertical gradient (frosted glass feel),
/// optional ambient top glow from `glow`, and an inner 1px specular top highlight.
#[allow(clippy::too_many_arguments)]
pub(crate) fn glass_card(
    c: &mut Canvas,
    rect: Rect,
    radius: f32,
    top_col: Rgb,
    bottom_col: Rgb,
    border: Rgb,
    glow: Option<Rgb>,
    sheen_alpha: f32,
    bg_alpha: f32,
) {
    let s = c.scale();
    let w = c.width_px() as i32;
    let h = c.height_px() as i32;
    let x0 = (rect.x * s).floor().max(0.0) as i32;
    let y0 = (rect.y * s).floor().max(0.0) as i32;
    let x1 = (rect.right() * s).ceil().min(w as f32) as i32;
    let y1 = (rect.bottom() * s).ceil().min(h as f32) as i32;
    let r = (radius * s).max(0.0).min((rect.width * s * 0.5).min(rect.height * s * 0.5));
    let rx0 = rect.x * s;
    let ry0 = rect.y * s;
    let rx1 = rect.right() * s;
    let ry1 = rect.bottom() * s;
    let rh = (ry1 - ry0).max(1.0);
    let glow_h = (52.0 * s).min(rh * 0.75).max(1.0);
    let stroke = (1.0 * s).max(1.0);

    for py in y0..y1 {
        let cy_p = py as f32 + 0.5;
        let t_y = ((cy_p - ry0) / rh).clamp(0.0, 1.0);
        let base_row = top_col.mix(bottom_col, t_y);
        let glow_t = if glow.is_some() && cy_p - ry0 < glow_h {
            let u = 1.0 - (cy_p - ry0) / glow_h;
            u * u * 0.14
        } else {
            0.0
        };
        let dy = if cy_p < ry0 + r {
            ry0 + r - cy_p
        } else if cy_p > ry1 - r {
            cy_p - (ry1 - r)
        } else {
            0.0
        };
        let ey = (cy_p - ry0).min(ry1 - cy_p);
        let dist_top = cy_p - ry0;

        for px in x0..x1 {
            let cx_p = px as f32 + 0.5;
            let dx = if cx_p < rx0 + r {
                rx0 + r - cx_p
            } else if cx_p > rx1 - r {
                cx_p - (rx1 - r)
            } else {
                0.0
            };
            let ex = (cx_p - rx0).min(rx1 - cx_p);

            let cov = if r <= 0.5 || (dx == 0.0 && dy == 0.0) {
                1.0
            } else {
                (r + 0.5 - (dx * dx + dy * dy).sqrt()).clamp(0.0, 1.0)
            };
            if cov <= 0.0 {
                continue;
            }

            let dist_in = if dx > 0.0 && dy > 0.0 {
                r - (dx * dx + dy * dy).sqrt()
            } else {
                ex.min(ey)
            };

            let mut col = if let Some(g) = glow {
                if glow_t > 0.0 { base_row.mix(g, glow_t) } else { base_row }
            } else {
                base_row
            };

            let mut is_border = false;
            if dist_in >= stroke && dist_in < stroke * 2.1 && dist_top < r.max(2.0 * s) + stroke * 1.5 && sheen_alpha > 0.0 {
                col = col.mix(Rgb::hex(0xffffff), sheen_alpha);
            }
            if dist_in < stroke {
                col = if dist_top < r * 0.6 + stroke * 1.2 {
                    border.mix(Rgb::hex(0xffffff), 0.14)
                } else {
                    border
                };
                is_border = true;
            }

            let target_a = if is_border {
                cov
            } else {
                cov * bg_alpha.clamp(0.0, 1.0)
            };
            c.blend_premul(px, py, col, target_a);
        }
    }
}

/// Seamless rounded glass outer panel mask (clips exterior corners cleanly to alpha=0).
pub(crate) fn clip_rounded_outer(c: &mut Canvas, radius: f32, border: Rgb, top_glow: Option<Rgb>) {
    let s = c.scale();
    let w = c.width_px() as i32;
    let h = c.height_px() as i32;
    let r = (radius * s).max(1.0).min((w as f32 * 0.5).min(h as f32 * 0.5));
    let stroke = (1.0 * s).max(1.0);
    let glow_h = (3.0 * s).max(2.0);
    for y in 0..h {
        let cy_p = y as f32 + 0.5;
        let dy = if cy_p < r {
            r - cy_p
        } else if cy_p > h as f32 - r {
            cy_p - (h as f32 - r)
        } else {
            0.0
        };
        let ey = cy_p.min(h as f32 - cy_p);
        for x in 0..w {
            let cx_p = x as f32 + 0.5;
            let dx = if cx_p < r {
                r - cx_p
            } else if cx_p > w as f32 - r {
                cx_p - (w as f32 - r)
            } else {
                0.0
            };
            let ex = cx_p.min(w as f32 - cx_p);
            let dist_in = if dx > 0.0 && dy > 0.0 {
                r - (dx * dx + dy * dy).sqrt()
            } else {
                ex.min(ey)
            };
            if dist_in <= -0.5 {
                c.clear_px(x, y);
            } else if dist_in < stroke {
                let cov = (dist_in + 0.5).clamp(0.0, 1.0);
                let col = if let Some(g) = top_glow {
                    if cy_p < glow_h { g.mix(border, (cy_p / glow_h).clamp(0.0, 1.0) * 0.45) } else { border }
                } else {
                    border
                };
                c.set_border_px(x, y, col, cov);
            } else if dist_in < stroke * 2.0 && cy_p < stroke * 2.4 {
                c.blend_premul(x, y, Rgb::hex(0xffffff), 0.14);
            }
        }
    }
}

/// Glossy rounded progress bar with recessed dark track and optional top highlight.
pub(crate) fn glossy_bar(c: &mut Canvas, rect: Rect, fraction: f32, track: Rgb, fill: Rgb) {
    let rad = rect.height * 0.5;
    c.fill_rounded(rect, rad, track, 1.0, true);
    c.stroke_rounded(rect, rad, track.mix(Rgb::hex(0xffffff), 0.10), 0.8);
    let f = fraction.clamp(0.0, 1.0);
    if f <= 0.005 {
        return;
    }
    let fw = (rect.width * f).max(rect.height.min(rect.width));
    let fill_r = Rect::new(rect.x, rect.y, fw, rect.height);
    c.fill_rounded(fill_r, rad, fill, 1.0, true);
    if rect.height >= 4.0 {
        let shine = Rect::new(rect.x + 2.0, rect.y + 1.0, (fw - 4.0).max(1.0), (rect.height * 0.36).max(1.0));
        c.fill_rounded(shine, rad * 0.6, fill.mix(Rgb::hex(0xffffff), 0.38), 0.55, true);
    }
}

/// Fallback bounds for built-in bitmap font when no system TTF is available.
fn glyph_bounds(ch: char) -> (usize, usize) {
    if ch == ' ' {
        return (0, 4);
    }
    let bits = crate::classic::font_glyph(ch);
    let mut min_x = bits[0].len();
    let mut max_x = 0;
    for row in &bits {
        for (x, &on) in row.iter().enumerate() {
            if on {
                if x < min_x { min_x = x; }
                if x + 1 > max_x { max_x = x + 1; }
            }
        }
    }
    if min_x >= max_x { (0, 4) } else { (min_x, max_x) }
}

/// Width of text in design units using the active TrueType font (or fallback).
pub(crate) fn prop_width(text: &str, scale: f32) -> f32 {
    if let Some(font) = system_font() {
        let px = font_px(scale);
        let mut w = 0.0_f32;
        for ch in plain(text).chars() {
            let m = font.metrics(ch, px);
            w += m.advance_width;
        }
        return w;
    }
    let mut w = 0.0_f32;
    let gap = 1.6 * scale;
    for ch in plain(text).chars() {
        if ch == ' ' {
            w += 4.6 * scale;
        } else {
            let (min_x, max_x) = glyph_bounds(ch);
            w += ((max_x - min_x) as f32).max(2.0) * scale + gap;
        }
    }
    w
}

/// Draws crisp anti-aliased text using Cascadia Code / Consolas (or bitmap fallback).
pub(crate) fn draw_prop_text(c: &mut Canvas, text: &str, x: f32, y: f32, colour: Rgb, scale: f32) {
    if let Some(font) = system_font() {
        let s = c.scale();
        let px_design = font_px(scale);
        let px_raster = (px_design * s).max(6.0);
        let px_tenths = (px_raster * 10.0).round() as u32;
        let ascent = font
            .horizontal_line_metrics(px_raster)
            .map(|lm| lm.ascent)
            .unwrap_or(px_raster * 0.78);
        let baseline_y = y * s + ascent;
        let mut cx = x * s;

        for ch in plain(text).chars() {
            let (metrics, bitmap) = rasterize_cached(font, ch, px_tenths);
            if metrics.width > 0 && metrics.height > 0 {
                let gx0 = (cx + metrics.xmin as f32).round() as i32;
                let gy0 = (baseline_y - metrics.height as f32 - metrics.ymin as f32).round() as i32;
                for row in 0..metrics.height {
                    let row_off = row * metrics.width;
                    for col in 0..metrics.width {
                        let cov = bitmap[row_off + col];
                        if cov > 0 {
                            // Gamma lift makes monospace strokes noticeably bolder & crisper on dark glass.
                            let a = (f32::from(cov) / 255.0).powf(0.70);
                            c.blend_premul(gx0 + col as i32, gy0 + row as i32, colour, a);
                        }
                    }
                }
            }
            cx += metrics.advance_width;
        }
        return;
    }

    // Bitmap fallback if no system TTF was found
    let mut cx = x;
    let gap = 1.6 * scale;
    for ch in plain(text).chars() {
        if ch == ' ' {
            cx += 4.6 * scale;
            continue;
        }
        let (min_x, max_x) = glyph_bounds(ch);
        let draw_x = cx - min_x as f32 * scale;
        crate::classic::glyph(c, ch, Point::new(draw_x, y), scale, colour);
        cx += ((max_x - min_x) as f32).max(2.0) * scale + gap;
    }
}

/// Cuts text by pixel width so nothing ever overflows a card or pill.
pub(crate) fn fit_text(text: &str, max_w: f32, scale: f32) -> String {
    if prop_width(text, scale) <= max_w {
        return text.to_owned();
    }
    let dots = "...";
    let dots_w = prop_width(dots, scale);
    let mut out = String::new();
    for ch in text.chars() {
        let mut next = out.clone();
        next.push(ch);
        if prop_width(&next, scale) + dots_w > max_w {
            break;
        }
        out = next;
    }
    out.push_str(dots);
    out
}

/// Word-wraps text by pixel width.
pub(crate) fn wrap_px(text: &str, max_w: f32, scale: f32, max_lines: usize) -> Vec<String> {
    let mut lines = Vec::new();
    let mut cur = String::new();
    for word in text.split_whitespace() {
        let candidate = if cur.is_empty() { word.to_owned() } else { format!("{cur} {word}") };
        if prop_width(&candidate, scale) <= max_w {
            cur = candidate;
        } else {
            if !cur.is_empty() {
                lines.push(cur);
                if lines.len() >= max_lines {
                    return lines;
                }
            }
            cur = fit_text(word, max_w, scale);
        }
    }
    if !cur.is_empty() && lines.len() < max_lines {
        lines.push(cur);
    }
    lines
}

pub(crate) fn line_h(scale: f32) -> f32 {
    if let Some(font) = system_font() {
        let px = font_px(scale);
        if let Some(lm) = font.horizontal_line_metrics(px) {
            return (lm.ascent - lm.descent).max(px);
        }
        return px * 1.18;
    }
    GLYPH * scale
}
