import sys
from PIL import Image

def test_grids(image_path):
    img = Image.open(image_path).convert("RGBA")
    w, h = img.size
    
    sizes = [32, 48, 96, 120]
    
    for s in sizes:
        if w % s == 0 and h % s == 0:
            print(f"Grid size {s}x{s} is a perfect fit: {w//s} cols, {h//s} rows.")
            cropped = img.crop((0, 0, s, s))
            cropped.save(f"test_{s}.png")

if __name__ == "__main__":
    test_grids("Archer-Skills-Pixel-Art-Icons2.webp")
