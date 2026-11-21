#!/usr/bin/env python3
"""
Gera os ativos gráficos compostos do README e Release do Wi-Fi Inspector 2.0:
  - docs/images/banner.png   (1280x640, gradiente #00B4D8 -> #5B4CF0, ícone, título, subtítulo e dashboard em perspectiva)
  - docs/images/radar.gif    (6 s a 5 fps a partir de 30 capturas PrintWindow do card do Radar)
  - docs/images/showcase.png (grade 2x2: Visão geral, Redes, Canais e Histórico de sinal)
Também otimiza todos os PNGs em docs/images/ para manter cada arquivo abaixo de 1,5 MB.
"""

from __future__ import annotations

import glob
import math
import os
import tempfile
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REPO_ROOT = Path(__file__).resolve().parent.parent
IMG_DIR = REPO_ROOT / "docs" / "images"
ICON_PATH = REPO_ROOT / "src" / "WiFiInspector" / "Assets" / "Square150x150Logo.scale-200.png"
RADAR_FRAMES_DIR = Path(tempfile.gettempdir()) / "wifi-inspector-radar-frames"


def load_font(size: int, bold: bool = False) -> ImageFont.FreeTypeFont | ImageFont.ImageFont:
    candidates = (
        ["C:/Windows/Fonts/segoeuib.ttf", "C:/Windows/Fonts/arialbd.ttf"]
        if bold
        else ["C:/Windows/Fonts/segoeui.ttf", "C:/Windows/Fonts/arial.ttf"]
    )
    for path in candidates:
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def make_gradient(width: int, height: int, c1: tuple[int, int, int], c2: tuple[int, int, int]) -> Image.Image:
    """Cria um gradiente diagonal suave de c1 (#00B4D8) a c2 (#5B4CF0)."""
    base = Image.new("RGBA", (width, height))
    px = base.load()
    for y in range(height):
        fy = y / max(1, height - 1)
        for x in range(width):
            fx = x / max(1, width - 1)
            t = max(0.0, min(1.0, 0.65 * fx + 0.35 * fy))
            r = int(c1[0] + (c2[0] - c1[0]) * t)
            g = int(c1[1] + (c2[1] - c1[1]) * t)
            b = int(c1[2] + (c2[2] - c1[2]) * t)
            px[x, y] = (r, g, b, 255)
    return base


def round_corners(im: Image.Image, radius: int) -> Image.Image:
    im = im.convert("RGBA")
    mask = Image.new("L", im.size, 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle((0, 0, im.size[0], im.size[1]), radius=radius, fill=255)
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    out.paste(im, (0, 0), mask)
    return out


def find_Perspective_coeffs(src_pts: list[tuple[float, float]], dst_pts: list[tuple[float, float]]) -> list[float]:
    """Calcula os 8 coeficientes da transformação de perspectiva do Pillow (mapeia destino -> origem)."""
    # Resolve sistema linear 8x8 sem depender de numpy
    A: list[list[float]] = []
    B: list[float] = []
    for (dx, dy), (sx, sy) in zip(dst_pts, src_pts):
        A.append([dx, dy, 1, 0, 0, 0, -sx * dx, -sx * dy])
        B.append(sx)
        A.append([0, 0, 0, dx, dy, 1, -sy * dx, -sy * dy])
        B.append(sy)

    n = 8
    for i in range(n):
        max_row = max(range(i, n), key=lambda r: abs(A[r][i]))
        A[i], A[max_row] = A[max_row], A[i]
        B[i], B[max_row] = B[max_row], B[i]
        pivot = A[i][i]
        for j in range(i, n):
            A[i][j] /= pivot
        B[i] /= pivot
        for r in range(n):
            if r != i and A[r][i] != 0:
                factor = A[r][i]
                for j in range(i, n):
                    A[r][j] -= factor * A[i][j]
                B[r] -= factor * B[i]
    return B


def build_banner() -> None:
    dash_path = IMG_DIR / "dashboard.png"
    if not dash_path.exists():
        raise FileNotFoundError(f"Arquivo ausente: {dash_path}")

    W, H = 1280, 640
    # Gradiente azul-petróleo (#00B4D8 -> #5B4CF0)
    bg = make_gradient(W, H, (0x00, 0xB4, 0xD8), (0x5B, 0x4C, 0xF0))

    # Brilho suave decorativo
    overlay = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    odraw = ImageDraw.Draw(overlay)
    for r in range(320, 40, -40):
        odraw.ellipse((60 - r, 110 - r, 60 + r, 110 + r), fill=(255, 255, 255, 4))
    bg = Image.alpha_composite(bg, overlay)

    # Preparar dashboard com cantos arredondados, sombra e perspectiva leve à direita
    dash = Image.open(dash_path).convert("RGBA")
    card_w = 700
    card_h = int(dash.height * (card_w / dash.width))
    dash_resized = dash.resize((card_w, card_h), Image.Resampling.LANCZOS)
    dash_rounded = round_corners(dash_resized, radius=16)

    # Borda sutil clara
    border_draw = ImageDraw.Draw(dash_rounded)
    border_draw.rounded_rectangle(
        (0, 0, card_w - 1, card_h - 1), radius=16, outline=(255, 255, 255, 70), width=2
    )

    # Perspectiva leve (inclinação suave 3D voltada para a esquerda)
    pad = 48
    canvas_w, canvas_h = card_w + pad * 2, card_h + pad * 2
    src_pts = [(0.0, 0.0), (float(card_w), 0.0), (float(card_w), float(card_h)), (0.0, float(card_h))]
    dst_pts = [
        (pad + 14.0, pad + 24.0),
        (pad + card_w - 6.0, pad + 0.0),
        (pad + card_w - 18.0, pad + card_h - 12.0),
        (pad + 0.0, pad + card_h - 32.0),
    ]
    coeffs = find_Perspective_coeffs(src_pts, dst_pts)
    warped = dash_rounded.transform(
        (canvas_w, canvas_h), Image.Transform.PERSPECTIVE, coeffs, Image.Resampling.BICUBIC
    )

    # Sombra projetada
    alpha = warped.getchannel("A")
    shadow_alpha = alpha.point(lambda p: int(p * 0.55))
    shadow = Image.new("RGBA", (canvas_w, canvas_h), (8, 12, 28, 0))
    shadow.putalpha(shadow_alpha)
    shadow = shadow.filter(ImageFilter.GaussianBlur(18))

    pos_x = 545
    pos_y = (H - canvas_h) // 2 + 12
    bg.alpha_composite(shadow, (pos_x + 12, pos_y + 18))
    bg.alpha_composite(warped, (pos_x, pos_y))

    # Coluna esquerda: ícone, título, subtítulo e badges
    left_x = 64
    if ICON_PATH.exists():
        icon = Image.open(ICON_PATH).convert("RGBA")
        # Recortar área útil do ícone ou redimensionar para 112x112 em um card translúcido
        bbox = icon.getbbox()
        if bbox:
            icon = icon.crop(bbox)
        icon = icon.resize((88, 88), Image.Resampling.LANCZOS)
        icon_bg = Image.new("RGBA", (116, 116), (0, 0, 0, 0))
        ib_draw = ImageDraw.Draw(icon_bg)
        ib_draw.rounded_rectangle(
            (0, 0, 115, 115), radius=26, fill=(15, 23, 42, 175), outline=(255, 255, 255, 80), width=2
        )
        icon_bg.alpha_composite(icon, ((116 - 88) // 2, (116 - 88) // 2))
        bg.alpha_composite(icon_bg, (left_x, 125))

    draw = ImageDraw.Draw(bg)
    title_font = load_font(56, bold=True)
    sub_font = load_font(24, bold=False)
    pill_font = load_font(16, bold=True)

    # Sombra leve do título
    draw.text((left_x + 2, 266), "Wi-Fi Inspector", font=title_font, fill=(10, 16, 35, 110))
    draw.text((left_x, 264), "Wi-Fi Inspector", font=title_font, fill=(255, 255, 255, 255))

    draw.text(
        (left_x, 336),
        "Inspetor de redes Wi-Fi para Windows 11",
        font=sub_font,
        fill=(235, 245, 255, 240),
    )

    # Pílulas de destaque
    pills = ["WinUI 3 · .NET 8", "Wi-Fi 6 / 6E / 7", "Radar · Canais · WPA3"]
    px_cursor = left_x
    py = 404
    for text in pills:
        tb = draw.textbbox((0, 0), text, font=pill_font)
        tw = tb[2] - tb[0]
        th = tb[3] - tb[1]
        pw, ph = tw + 28, th + 16
        if px_cursor + pw > 550:
            px_cursor = left_x
            py += ph + 12
        pill_layer = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
        pdraw = ImageDraw.Draw(pill_layer)
        pdraw.rounded_rectangle(
            (0, 0, pw - 1, ph - 1),
            radius=ph // 2,
            fill=(15, 23, 42, 135),
            outline=(255, 255, 255, 90),
            width=1,
        )
        pdraw.text((14, 7), text, font=pill_font, fill=(255, 255, 255, 245))
        bg.alpha_composite(pill_layer, (px_cursor, py))
        px_cursor += pw + 10

    out_path = IMG_DIR / "banner.png"
    bg.convert("RGB").save(out_path, format="PNG", optimize=True)
    print(f"Gerado: {out_path} ({out_path.stat().st_size / 1024:.1f} KB)")


def crop_radar_box(im: Image.Image) -> Image.Image:
    """Recorta a área do card do Radar na página Visão geral (janela 1440x900)."""
    w, h = im.size
    # Na página Visão geral (1440x900) com NavigationView aberto (240px) à esquerda:
    # Coluna 0 = Conexão atual + Sinal (2 min); Coluna 1 = Card do Radar.
    left = int(w * 0.585)
    top = int(h * 0.115)
    right = int(w * 0.980)
    bottom = int(h * 0.805)
    return im.crop((left, top, right, bottom))


def build_radar_gif() -> None:
    frames_paths = sorted(glob.glob(str(RADAR_FRAMES_DIR / "frame_*.png")))
    frames: list[Image.Image] = []

    if len(frames_paths) >= 10:
        for fp in frames_paths[:30]:
            im = Image.open(fp).convert("RGB")
            cropped = crop_radar_box(im)
            frames.append(cropped)
    else:
        # Fallback caso os quadros temporários não estejam presentes: usa dashboard.png
        dash_path = IMG_DIR / "dashboard.png"
        im = Image.open(dash_path).convert("RGB")
        cropped = crop_radar_box(im)
        frames = [cropped.copy() for _ in range(30)]

    # Quantizar com paleta global para animação limpa e leve (< 4 MB)
    quantized = [f.quantize(colors=128, method=Image.Quantize.MEDIANCUT) for f in frames]
    out_path = IMG_DIR / "radar.gif"
    quantized[0].save(
        out_path,
        save_all=True,
        append_images=quantized[1:],
        duration=200,  # 5 fps (30 frames = 6.0 s)
        loop=0,
        optimize=True,
    )
    print(f"Gerado: {out_path} ({out_path.stat().st_size / 1024:.1f} KB, {len(quantized)} quadros)")


def build_showcase() -> None:
    names = ["dashboard.png", "networks.png", "channels-24.png", "history.png"]
    imgs = [Image.open(IMG_DIR / n).convert("RGBA") for n in names]

    cell_w, cell_h = 720, 450
    gap = 20
    pad = 24
    W = pad * 2 + cell_w * 2 + gap
    H = pad * 2 + cell_h * 2 + gap

    bg = make_gradient(W, H, (0x0D, 0x13, 0x22), (0x1B, 0x24, 0x3B))
    positions = [
        (pad, pad),
        (pad + cell_w + gap, pad),
        (pad, pad + cell_h + gap),
        (pad + cell_w + gap, pad + cell_h + gap),
    ]

    for im, (x, y) in zip(imgs, positions):
        thumb = im.resize((cell_w, cell_h), Image.Resampling.LANCZOS)
        rounded = round_corners(thumb, radius=12)
        bdraw = ImageDraw.Draw(rounded)
        bdraw.rounded_rectangle(
            (0, 0, cell_w - 1, cell_h - 1), radius=12, outline=(255, 255, 255, 45), width=1
        )
        bg.alpha_composite(rounded, (x, y))

    out_path = IMG_DIR / "showcase.png"
    bg.convert("RGB").save(out_path, format="PNG", optimize=True)
    print(f"Gerado: {out_path} ({out_path.stat().st_size / 1024:.1f} KB)")


def optimize_all_pngs() -> None:
    for png in sorted(IMG_DIR.glob("*.png")):
        im = Image.open(png)
        # Converter RGBA sem transparência real para RGB reduz bastante o tamanho
        if im.mode == "RGBA":
            extrema = im.getextrema()
            if len(extrema) == 4 and extrema[3][0] == 255:
                im = im.convert("RGB")
        im.save(png, format="PNG", optimize=True)
        size_kb = png.stat().st_size / 1024
        if png.stat().st_size > 1_500_000:
            # Se ainda passar de 1.5 MB, quantiza suavemente em 256 cores
            q = im.convert("RGB").quantize(colors=256, method=Image.Quantize.FASTOCTREE)
            q.save(png, format="PNG", optimize=True)
            size_kb = png.stat().st_size / 1024
        print(f"Otimizado: {png.name:20s} -> {im.size[0]}x{im.size[1]} ({size_kb:.1f} KB)")


if __name__ == "__main__":
    build_banner()
    build_radar_gif()
    build_showcase()
    optimize_all_pngs()
