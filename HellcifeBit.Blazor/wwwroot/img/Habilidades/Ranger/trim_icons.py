import sys
import os
from PIL import Image

def trim_bg(image_path):
    img = Image.open(image_path).convert("RGBA")
    w, h = img.size
    pixels = img.load()
    bg_color = (48, 35, 30, 255)
    
    def is_bg(x, y):
        c = pixels[x, y]
        return abs(c[0]-bg_color[0]) < 10 and abs(c[1]-bg_color[1]) < 10 and abs(c[2]-bg_color[2]) < 10
        
    min_x, max_x = w, 0
    min_y, max_y = h, 0
    
    found = False
    for y in range(h):
        for x in range(w):
            if not is_bg(x, y):
                min_x = min(min_x, x)
                max_x = max(max_x, x)
                min_y = min(min_y, y)
                max_y = max(max_y, y)
                found = True
                
    if found:
        cropped = img.crop((min_x, min_y, max_x+1, max_y+1))
        # Remove background completely for transparency (optional, but good for icons)
        cw, ch = cropped.size
        c_pixels = cropped.load()
        for cy in range(ch):
            for cx in range(cw):
                c = c_pixels[cx, cy]
                if abs(c[0]-bg_color[0]) < 10 and abs(c[1]-bg_color[1]) < 10 and abs(c[2]-bg_color[2]) < 10:
                    c_pixels[cx, cy] = (0, 0, 0, 0)
        cropped.save(image_path)

if __name__ == "__main__":
    for i in range(1, 49):
        path = f"Icon_{i}.png"
        if os.path.exists(path):
            trim_bg(path)
    print("Trimming and transparency completed.")
