import sys
from PIL import Image
import os

def crop_icons(image_path):
    img = Image.open(image_path).convert("RGBA")
    w, h = img.size
    print(f"Image size: {w}x{h}")
    
    pixels = img.load()
    bg_color = pixels[0, 0]
    print(f"Background color: {bg_color}")
    
    visited = set()
    boxes = []
    
    for y in range(h):
        for x in range(w):
            color = pixels[x, y]
            # Consider non-background pixels
            if abs(color[0] - bg_color[0]) > 5 or abs(color[1] - bg_color[1]) > 5 or abs(color[2] - bg_color[2]) > 5:
                if (x, y) not in visited:
                    # BFS
                    q = [(x, y)]
                    visited.add((x, y))
                    min_x, max_x = x, x
                    min_y, max_y = y, y
                    
                    while q:
                        cx, cy = q.pop(0)
                        for dx, dy in [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)]:
                            nx, ny = cx + dx, cy + dy
                            if 0 <= nx < w and 0 <= ny < h:
                                if (nx, ny) not in visited:
                                    n_color = pixels[nx, ny]
                                    if abs(n_color[0] - bg_color[0]) > 5 or abs(n_color[1] - bg_color[1]) > 5 or abs(n_color[2] - bg_color[2]) > 5:
                                        visited.add((nx, ny))
                                        q.append((nx, ny))
                                        min_x = min(min_x, nx)
                                        max_x = max(max_x, nx)
                                        min_y = min(min_y, ny)
                                        max_y = max(max_y, ny)
                                        
                    boxes.append((min_x, min_y, max_x, max_y))

    # filter small noise
    boxes = [b for b in boxes if (b[2]-b[0]) > 20 and (b[3]-b[1]) > 20]
    print(f"Found {len(boxes)} components")
    
    if len(boxes) == 0:
        return
        
    # Find mode of width/height to guess the grid size
    widths = [b[2]-b[0] for b in boxes]
    heights = [b[3]-b[1] for b in boxes]
    avg_w = sum(widths) // len(widths)
    avg_h = sum(heights) // len(heights)
    print(f"Average size: {avg_w}x{avg_h}")
    
    # We should merge boxes that are close to each other or just assume a grid.
    # Since they might be broken up, let's group by bounding boxes that intersect or are close.
    # Alternatively, just save them.
    # Let's save the boxes
    boxes.sort(key=lambda b: (b[1] // (avg_h + 10), b[0]))
    
    for i, b in enumerate(boxes[:10]):
        print(f"Box {i}: {b}")
        cropped = img.crop((b[0], b[1], b[2]+1, b[3]+1))
        # Optional: remove background from the cropped image
        c_pixels = cropped.load()
        cw, ch = cropped.size
        for cy in range(ch):
            for cx in range(cw):
                cc = c_pixels[cx, cy]
                if abs(cc[0] - bg_color[0]) < 5 and abs(cc[1] - bg_color[1]) < 5 and abs(cc[2] - bg_color[2]) < 5:
                    c_pixels[cx, cy] = (0, 0, 0, 0)
        cropped.save(f"test_icon_{i+1}.png")

if __name__ == "__main__":
    crop_icons("Archer-Skills-Pixel-Art-Icons2.webp")
