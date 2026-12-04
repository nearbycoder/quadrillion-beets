"""Shrinks Chrome's PDF, adds the bookmarks and the title, and puts it on the site."""
import io, json, os
import pikepdf
from pikepdf import Name, OutlineItem, PdfImage
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
pdf = pikepdf.open(ROOT + '/build/guide/raw.pdf')
done = 0
for o in pdf.objects:
    # painted art with a see-through background is stored unpacked, and the maps are sharper than paper needs
    if not isinstance(o, pikepdf.Stream) or o.get('/Subtype') != Name.Image or o.get('/ColorSpace') == Name.DeviceGray or o.Width * o.Height < 20000: continue
    raw = len(o.read_raw_bytes())
    if o.get('/Filter') == Name.DCTDecode and raw < 420000: continue
    im = PdfImage(o).as_pil_image().convert('RGB')
    b = io.BytesIO()
    im.save(b, 'JPEG', quality=80, optimize=True, progressive=True)
    if len(b.getvalue()) < raw * .9:
        o.write(b.getvalue(), filter=Name.DCTDecode)
        done += 1
with pdf.open_outline() as ol:
    ol.root.clear()
    for t, i in json.load(open(ROOT + '/build/guide/outline.json')): ol.root.append(OutlineItem(t, i))
with pdf.open_metadata() as m:
    m['dc:title'] = 'Quadrillion Beets: The Complete Strategy Guide'
pdf.docinfo['/Title'] = 'Quadrillion Beets: The Complete Strategy Guide'
pdf.Root.PageMode = Name.UseNone
out = ROOT + '/site/strategy-guide.pdf'
pdf.save(out, compress_streams=True, object_stream_mode=pikepdf.ObjectStreamMode.generate, linearize=True)
print(len(pdf.pages), 'pages,', round(os.path.getsize(out) / 1e6, 1), 'MB,', done, 'pictures packed')
