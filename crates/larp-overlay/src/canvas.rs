//! Shapes and text drawn into a premultiplied picture.

use crate::geometry::{Rect, Size};
use crate::theme::Rgb;

/// A panel drawn: `width` x `height` pixels, rows top to bottom.
#[derive(Debug, Clone, PartialEq)]
pub struct Picture {
    pub width: u32,
    pub height: u32,
    /// Premultiplied display RGB and its matching eight-bit alpha plane.
    pub pixels: Vec<[u8; 3]>,
    pub alpha: Vec<u8>,
}

/// Draws in design units onto pixels `scale` times as fine. Edges are
/// smoothed by how much of a pixel they cover.
pub struct Canvas {
    scale: f32,
    width: u32,
    height: u32,
    pixels: Vec<[u8; 3]>,
    alpha: Vec<u8>,
    opacity: u8,
}

fn premultiply(colour: Rgb, alpha: u8) -> [u8; 3] {
    colour.0.map(|v| ((u16::from(v) * u16::from(alpha) + 127) / 255) as u8)
}

// Coverage interpolates between two premultiplied pixels. A surface
// replaces the background at the same opacity, so cards never stack up
// to an opaque fill. Ink and controls use a target alpha of 255.
fn paint(pixel: &mut [u8; 3], alpha: &mut u8, colour: Rgb, target: u8, cover: f32) {
    if cover >= 1.0 {
        *pixel = colour.0;
        *alpha = target;
    } else if cover > 0.0 {
        *pixel = Rgb(*pixel).mix(colour, cover).0;
        *alpha = (f32::from(*alpha) + (f32::from(target) - f32::from(*alpha)) * cover).round() as u8;
    }
}

impl Canvas {
    pub fn panel(size: Size, scale: f32, background: Rgb, percent: u32) -> Self {
        let opacity = ((percent.clamp(40, 100) * 255 + 50) / 100) as u8;
        let valid = scale.is_finite() && scale > 0.0 && size.width > 0.0 && size.height > 0.0;
        let width = (size.width * scale).round().max(1.0) as u32;
        let height = (size.height * scale).round().max(1.0) as u32;
        // Bound allocations even if a caller passes an invalid output size.
        let valid = valid && width <= 16384 && height <= 16384 && width * height <= 8192 * 4320;
        let (width, height) = if valid { (width, height) } else { (1, 1) };
        Self {
            scale: if valid { scale } else { 1.0 },
            width,
            height,
            pixels: vec![premultiply(background, opacity); width as usize * height as usize],
            alpha: vec![opacity; width as usize * height as usize],
            opacity,
        }
    }

    pub fn scale(&self) -> f32 {
        self.scale
    }

    pub(crate) fn width_px(&self) -> u32 {
        self.width
    }

    pub(crate) fn height_px(&self) -> u32 {
        self.height
    }

    pub(crate) fn clear_px(&mut self, x: i32, y: i32) {
        if (0..self.width as i32).contains(&x) && (0..self.height as i32).contains(&y) {
            let i = y as usize * self.width as usize + x as usize;
            self.pixels[i] = [0, 0, 0];
            self.alpha[i] = 0;
        }
    }

    pub(crate) fn set_border_px(&mut self, x: i32, y: i32, colour: Rgb, cov: f32) {
        if (0..self.width as i32).contains(&x) && (0..self.height as i32).contains(&y) {
            let i = y as usize * self.width as usize + x as usize;
            let a = (cov.clamp(0.0, 1.0) * 255.0).round() as u8;
            self.pixels[i] = premultiply(colour, a);
            self.alpha[i] = a;
        }
    }

    pub(crate) fn blend_premul(&mut self, x: i32, y: i32, colour: Rgb, src_a: f32) {
        if (0..self.width as i32).contains(&x) && (0..self.height as i32).contains(&y) {
            let a = src_a.clamp(0.0, 1.0);
            if a <= 0.0 {
                return;
            }
            let i = y as usize * self.width as usize + x as usize;
            let dst = self.pixels[i];
            let da = f32::from(self.alpha[i]) / 255.0;
            let out_a = a + da * (1.0 - a);
            self.pixels[i] = std::array::from_fn(|k| {
                (f32::from(colour.0[k]) * a + f32::from(dst[k]) * (1.0 - a))
                    .round()
                    .clamp(0.0, 255.0) as u8
            });
            self.alpha[i] = (out_a * 255.0).round().clamp(0.0, 255.0) as u8;
        }
    }

    pub fn opacity(&self) -> u8 {
        self.opacity
    }

    /// Smoothly filled rounded rectangle. `alpha_mul` is 0.0..=1.0 (multiplies panel opacity if `panel_alpha` is true, or 255 if false).
    pub(crate) fn fill_rounded(&mut self, rect: Rect, radius: f32, colour: Rgb, alpha_mul: f32, opaque: bool) {
        let s = self.scale;
        let x0 = (rect.x * s).floor().max(0.0) as i32;
        let y0 = (rect.y * s).floor().max(0.0) as i32;
        let x1 = (rect.right() * s).ceil().min(self.width as f32) as i32;
        let y1 = (rect.bottom() * s).ceil().min(self.height as f32) as i32;
        let r = (radius * s).max(0.0).min((rect.width * s * 0.5).min(rect.height * s * 0.5));
        let target_a = if opaque {
            (alpha_mul.clamp(0.0, 1.0) * 255.0).round() as u8
        } else {
            (alpha_mul.clamp(0.0, 1.0) * f32::from(self.opacity)).round() as u8
        };
        let rx0 = rect.x * s;
        let ry0 = rect.y * s;
        let rx1 = rect.right() * s;
        let ry1 = rect.bottom() * s;
        let w = self.width as i32;
        for py in y0..y1 {
            let cy_p = py as f32 + 0.5;
            let dy = if cy_p < ry0 + r {
                ry0 + r - cy_p
            } else if cy_p > ry1 - r {
                cy_p - (ry1 - r)
            } else {
                0.0
            };
            for px in x0..x1 {
                let cx_p = px as f32 + 0.5;
                let dx = if cx_p < rx0 + r {
                    rx0 + r - cx_p
                } else if cx_p > rx1 - r {
                    cx_p - (rx1 - r)
                } else {
                    0.0
                };
                let cov = if r <= 0.5 || (dx == 0.0 && dy == 0.0) {
                    1.0
                } else {
                    (r + 0.5 - (dx * dx + dy * dy).sqrt()).clamp(0.0, 1.0)
                };
                if cov <= 0.0 {
                    continue;
                }
                let i = (py * w + px) as usize;
                let src = if opaque { colour.0 } else { premultiply(colour, target_a) };
                if cov >= 1.0 && (opaque && target_a == 255) {
                    self.pixels[i] = src;
                    self.alpha[i] = 255;
                } else {
                    let a_eff = cov * (f32::from(target_a) / 255.0);
                    let dst = self.pixels[i];
                    let da = f32::from(self.alpha[i]) / 255.0;
                    let out_a = a_eff + da * (1.0 - a_eff);
                    self.pixels[i] = std::array::from_fn(|k| {
                        (f32::from(colour.0[k]) * a_eff + f32::from(dst[k]) * (1.0 - a_eff))
                            .round()
                            .clamp(0.0, 255.0) as u8
                    });
                    self.alpha[i] = (out_a * 255.0).round().clamp(0.0, 255.0) as u8;
                }
            }
        }
    }

    /// Crisp anti-aliased rounded rectangle border.
    pub(crate) fn stroke_rounded(&mut self, rect: Rect, radius: f32, colour: Rgb, thickness: f32) {
        let s = self.scale;
        let x0 = (rect.x * s).floor().max(0.0) as i32;
        let y0 = (rect.y * s).floor().max(0.0) as i32;
        let x1 = (rect.right() * s).ceil().min(self.width as f32) as i32;
        let y1 = (rect.bottom() * s).ceil().min(self.height as f32) as i32;
        let r = (radius * s).max(0.0).min((rect.width * s * 0.5).min(rect.height * s * 0.5));
        let t = (thickness * s).max(1.0);
        let rx0 = rect.x * s;
        let ry0 = rect.y * s;
        let rx1 = rect.right() * s;
        let ry1 = rect.bottom() * s;
        let w = self.width as i32;
        for py in y0..y1 {
            let cy_p = py as f32 + 0.5;
            let dy = if cy_p < ry0 + r {
                ry0 + r - cy_p
            } else if cy_p > ry1 - r {
                cy_p - (ry1 - r)
            } else {
                0.0
            };
            let ey = (cy_p - ry0).min(ry1 - cy_p);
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
                let cov = if dx > 0.0 && dy > 0.0 {
                    let dist = (dx * dx + dy * dy).sqrt();
                    let outer = (r + 0.5 - dist).clamp(0.0, 1.0);
                    let inner = (dist - (r - t) + 0.5).clamp(0.0, 1.0);
                    outer.min(inner)
                } else if ey <= t || ex <= t {
                    let d = ex.min(ey);
                    (d + 0.5).clamp(0.0, 1.0).min((t - d + 0.5).clamp(0.0, 1.0))
                } else {
                    0.0
                };
                if cov > 0.0 {
                    let i = (py * w + px) as usize;
                    paint(&mut self.pixels[i], &mut self.alpha[i], colour, 255, cov);
                }
            }
        }
    }

    /// The nearest pixel boundary, in design units.
    pub fn snap(&self, v: f32) -> f32 {
        let snapped = (v * self.scale).round() / self.scale;
        if snapped.is_finite() { snapped } else { v }
    }

    /// Lays `colour` over a pixel by `cover` (0 to 1), inside the clip.
    pub(crate) fn blend(&mut self, x: i32, y: i32, colour: Rgb, cover: f32) {
        if (0..self.width as i32).contains(&x) && (0..self.height as i32).contains(&y) && cover.is_finite() {
            let i = y as usize * self.width as usize + x as usize;
            paint(&mut self.pixels[i], &mut self.alpha[i], colour, 255, cover);
        }
    }

    pub fn fill(&mut self, rect: Rect, colour: Rgb) {
        self.put(rect, colour.0, 255);
    }

    /// The title's row or the selected one, at the panel's opacity.
    pub fn surface(&mut self, rect: Rect, colour: Rgb) {
        self.put(rect, premultiply(colour, self.opacity), self.opacity);
    }

    /// Edges on whole pixels.
    fn put(&mut self, rect: Rect, pixel: [u8; 3], alpha: u8) {
        let edge = |v: f32, most: u32| ((v * self.scale).round().max(0.0) as u32).min(most) as usize;
        let (x0, x1) = (edge(rect.x, self.width), edge(rect.right(), self.width));
        for y in edge(rect.y, self.height)..edge(rect.bottom(), self.height) {
            if x0 < x1 {
                let row = y * self.width as usize;
                self.pixels[row + x0..row + x1].fill(pixel);
                self.alpha[row + x0..row + x1].fill(alpha);
            }
        }
    }

    /// Draws a rounded 1px hairline border, a subtle top accent bar, and clears pixels
    /// outside the rounded corner radius (VODKA/KYZE card style).
    pub(crate) fn round_corners(&mut self, radius: i32, border: Rgb, accent: Rgb) {
        let w = self.width as i32;
        let h = self.height as i32;
        let r = radius.min(w / 2).min(h / 2).max(1);
        let rf = r as f32;
        let stroke = (self.scale).round().max(1.0) as i32;
        let accent_h = (2.0 * self.scale).round().max(2.0) as i32;

        for y in 0..h {
            for x in 0..w {
                // Distance to inner corner box
                let cx = if x < r {
                    rf - (x as f32 + 0.5)
                } else if x >= w - r {
                    (x as f32 + 0.5) - (w - r) as f32
                } else {
                    0.0
                };
                let cy = if y < r {
                    rf - (y as f32 + 0.5)
                } else if y >= h - r {
                    (y as f32 + 0.5) - (h - r) as f32
                } else {
                    0.0
                };
                let dist = (cx * cx + cy * cy).sqrt();
                let idx = (y * w + x) as usize;
                if cx > 0.0 && cy > 0.0 && dist > rf {
                    self.pixels[idx] = [0, 0, 0];
                    self.alpha[idx] = 0;
                } else if (cx > 0.0 && cy > 0.0 && dist >= rf - stroke as f32)
                    || x < stroke
                    || x >= w - stroke
                    || y < stroke
                    || y >= h - stroke
                {
                    let col = if y < accent_h + stroke && x >= r && x < w - r {
                        accent
                    } else {
                        border
                    };
                    self.pixels[idx] = col.0;
                    self.alpha[idx] = 255;
                } else if y >= stroke && y < stroke + accent_h && x >= r && x < w - r {
                    self.pixels[idx] = accent.0;
                    self.alpha[idx] = 255;
                }
            }
        }
    }

    pub fn finish(self) -> Picture {
        Picture { alpha: self.alpha, width: self.width, height: self.height, pixels: self.pixels }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn rectangles_are_whole_pixels_inside_the_picture() {
        let white = Rgb::hex(0xffffff);
        let mut c = Canvas::panel(Size::new(10.0, 4.0), 1.5, Rgb::hex(0), 40);
        c.fill(Rect::new(1.0, 1.0, 2.0, 1.0), white);
        c.surface(Rect::new(-5.0, 3.0, 99.0, 99.0), white);
        c.blend(0, 0, white, 0.5);
        c.blend(-1, 99, white, 1.0);
        let p = c.finish();
        assert_eq!((p.width, p.height), (15, 6));
        let at = |x: usize, y: usize| (p.pixels[y * 15 + x][0], p.alpha[y * 15 + x]);
        // 1.5 to 4.5 and 1.5 to 3: each edge at its nearest pixel.
        assert_eq!([at(1, 2), at(2, 2), at(4, 2), at(5, 2), at(2, 1), at(2, 3)], [(0, 102), (255, 255), (255, 255), (0, 102), (0, 102), (0, 102)]);
        assert_eq!((at(0, 5), at(14, 5)), ((102, 102), (102, 102)));
        assert_eq!(at(0, 0), (128, 179));
        for scale in [0.0, f32::NAN, f32::INFINITY, 1e9] {
            let mut c = Canvas::panel(Size::new(10.0, 4.0), scale, white, 100);
            c.fill(Rect::new(0.0, 0.0, 10.0, 4.0), white);
            assert_eq!(c.finish().width, 1);
        }
    }
}
