import sys
import os
from PIL import Image

def crop_grid(image_path):
    img = Image.open(image_path).convert("RGBA")
    w, h = img.size
    print(f"Image size: {w}x{h}")
    
    # We want to find the exact boundaries of the 8x6 grid of icons.
    # The icons are framed with a dark border. 
    # Let's find all rows and columns that are NOT the background color.
    pixels = img.load()
    bg_color = (48, 35, 30, 255) # found from earlier
    
    # Check tolerance
    def is_bg(color):
        return abs(color[0]-bg_color[0]) < 10 and abs(color[1]-bg_color[1]) < 10 and abs(color[2]-bg_color[2]) < 10
        
    non_bg_x = []
    for x in range(w):
        is_empty = True
        for y in range(h):
            if not is_bg(pixels[x, y]):
                is_empty = False
                break
        if not is_empty:
            non_bg_x.append(x)
            
    non_bg_y = []
    for y in range(h):
        is_empty = True
        for x in range(w):
            if not is_bg(pixels[x, y]):
                is_empty = False
                break
        if not is_empty:
            non_bg_y.append(y)
            
    # Find contiguous ranges in non_bg_x and non_bg_y
    def get_ranges(indices):
        if not indices: return []
        ranges = []
        start = indices[0]
        prev = indices[0]
        for idx in indices[1:]:
            if idx > prev + 5: # tolerance for small gaps
                ranges.append((start, prev))
                start = idx
            prev = idx
        ranges.append((start, prev))
        return ranges
        
    cols = get_ranges(non_bg_x)
    rows = get_ranges(non_bg_y)
    
    print(f"Found {len(cols)} columns")
    print(f"Found {len(rows)} rows")
    
    print(f"Columns: {cols}")
    print(f"Rows: {rows}")
    
    # If we found 8 cols and 6 rows, crop them
    if len(cols) == 8 and len(rows) == 6:
        idx = 1
        for ry in rows:
            for cx in cols:
                cropped = img.crop((cx[0], ry[0], cx[1]+1, ry[1]+1))
                cropped.save(f"Icon_{idx}.png")
                idx += 1
        print("Cropped successfully!")
    else:
        print("Could not find exact 8x6 grid. Adjusting...")
        # fallback: split by 8x6 using bounding box of all non-bg
        if cols and rows:
            min_x, max_x = cols[0][0], cols[-1][1]
            min_y, max_y = rows[0][0], rows[-1][1]
            icon_w = (max_x - min_x) / 8.0
            icon_h = (max_y - min_y) / 6.0
            idx = 1
            for r in range(6):
                for c in range(8):
                    x0 = int(min_x + c * icon_w)
                    y0 = int(min_y + r * icon_h)
                    x1 = int(min_x + (c+1) * icon_w)
                    y1 = int(min_y + (r+1) * icon_h)
                    cropped = img.crop((x0, y0, x1, y1))
                    cropped.save(f"Icon_{idx}.png")
                    idx += 1
            print("Fallback crop completed.")

if __name__ == "__main__":
    crop_grid("Archer-Skills-Pixel-Art-Icons2.webp")
