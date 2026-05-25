import sys
from PIL import Image

def crop_exact(image_path):
    img = Image.open(image_path).convert("RGBA")
    w, h = img.size
    print(f"Image size: {w}x{h}")
    
    icon_w = w / 8.0
    icon_h = h / 6.0
    
    idx = 1
    for r in range(6):
        for c in range(8):
            x0 = int(c * icon_w)
            y0 = int(r * icon_h)
            x1 = int((c+1) * icon_w)
            y1 = int((r+1) * icon_h)
            cropped = img.crop((x0, y0, x1, y1))
            
            # Find the inner actual icon by stripping borders (brown color)
            # Or just save it as is. Since we want to rename the icons, let's just save the grid cell.
            cropped.save(f"Icon_{idx}.png")
            idx += 1
    print("Exact crop completed.")

if __name__ == "__main__":
    crop_exact("Archer-Skills-Pixel-Art-Icons2.webp")
