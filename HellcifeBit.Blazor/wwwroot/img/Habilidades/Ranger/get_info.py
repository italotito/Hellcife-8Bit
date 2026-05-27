import sys
from PIL import Image

def get_info(image_path):
    img = Image.open(image_path).convert("RGBA")
    w, h = img.size
    print(f"Image size: {w}x{h}")

    # let's try to detect grid by checking empty rows and columns
    pixels = img.load()
    
    row_empty = []
    for y in range(h):
        empty = True
        for x in range(w):
            if pixels[x, y][3] > 0:
                empty = False
                break
        row_empty.append(empty)
        
    col_empty = []
    for x in range(w):
        empty = True
        for y in range(h):
            if pixels[x, y][3] > 0:
                empty = False
                break
        col_empty.append(empty)

    print("Non-empty row ranges:")
    ranges_y = []
    start = None
    for y, empty in enumerate(row_empty):
        if not empty and start is None:
            start = y
        elif empty and start is not None:
            ranges_y.append((start, y))
            start = None
    if start is not None:
        ranges_y.append((start, h))
    print(ranges_y)
    
    print("Non-empty col ranges:")
    ranges_x = []
    start = None
    for x, empty in enumerate(col_empty):
        if not empty and start is None:
            start = x
        elif empty and start is not None:
            ranges_x.append((start, x))
            start = None
    if start is not None:
        ranges_x.append((start, w))
    print(ranges_x)

if __name__ == "__main__":
    get_info("Archer-Skills-Pixel-Art-Icons2.webp")
