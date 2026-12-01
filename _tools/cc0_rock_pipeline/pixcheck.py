from PIL import Image
import sys, os
for f in sys.argv[1:]:
    im = Image.open(f).convert('RGB')
    print(os.path.basename(f), im.size, 'corner', im.getpixel((2,2)), 'topcenter', im.getpixel((im.width//2, 50)))
