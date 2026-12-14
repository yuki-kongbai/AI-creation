"""Image-based checks for the two reported defects, including bad controls.

Only reads actual WPF renders; this does not create or edit character artwork.
The crops are documented eye regions on the reviewed pose sheet at 260x270.
"""
import json
from collections import deque
from pathlib import Path
from PIL import Image

root = Path(__file__).resolve().parents[1]
directory = root / 'screenshots' / 'sit-blink-fix'
results = []

def load(name):
    return Image.open(directory / (name + '.png')).convert('RGBA')

def check(name, condition, evidence):
    results.append({'name': name, 'passed': bool(condition), 'evidence': evidence})

def eye_metrics(image, offset=0, image_offset=(0, 0)):
    result = []
    for left, top, right, bottom in [(80, 98, 107, 124), (126, 98, 154, 124)]:
        def pixel(x, y):
            return image.getpixel((x + image_offset[0], y + image_offset[1]))
        points = {(x, y) for y in range(top + offset, bottom + offset) for x in range(left, right)
                  if pixel(x, y)[3] > 220 and max(pixel(x, y)[:3]) < 110}
        groups = []
        while points:
            seed = points.pop()
            group, queue = {seed}, deque([seed])
            while queue:
                x, y = queue.popleft()
                for dx in [-1, 0, 1]:
                    for dy in [-1, 0, 1]:
                        neighbor = x + dx, y + dy
                        if neighbor in points:
                            points.remove(neighbor)
                            group.add(neighbor)
                            queue.append(neighbor)
            if len(group) >= 25:
                groups.append(len(group))
        blue = 0
        for y in range(106 + offset, 120 + offset):
            for x in range(left + 8, right - 5):
                r, g, b, a = pixel(x, y)
                blue += a > 220 and b > 130 and g > 100 and r < 170 and b - r > 25
        result.append({'iris_pixels': blue, 'major_eye_strokes': len(groups)})
    return result

def is_closed(metrics):
    return all(x['iris_pixels'] <= 2 and x['major_eye_strokes'] == 1 for x in metrics)

def lower_body_difference(first, second):
    changed, visible = 0, 0
    for y in range(160, 258):
        for x in range(40, 211):
            a, b = first.getpixel((x, y)), second.getpixel((x, y))
            if max(a[3], b[3]) < 30:
                continue
            visible += 1
            changed += sum(abs(i-j) for i, j in zip(a, b)) > 90
    return changed / max(1, visible)

for pose, offset in [('standing', 0), ('seated', 27)]:
    opened = eye_metrics(load(f'bare-{pose}-eyes-0'), offset)
    closed = eye_metrics(load(f'bare-{pose}-eyes-2'), offset)
    check(f'{pose}: open eyes contain actual iris pixels', all(x['iris_pixels'] > 20 for x in opened), opened)
    check(f'{pose}: closed eyes have one stroke per eye and no iris remnants', is_closed(closed), closed)
    zoomed = load(f'bare-{pose}-eyes-2-200pct').resize((260, 270), Image.Resampling.LANCZOS)
    zoomed_metrics = eye_metrics(zoomed, offset)
    check(f'{pose}: closed eyes remain clean at 200%', is_closed(zoomed_metrics), zoomed_metrics)

seated = load('bare-seated-eyes-0')
bad_compression = load('known-bad-compressed-standing')
score = lower_body_difference(seated, bad_compression)
check('seated: lower body differs from compressed standing posture', score > .25, {'changed_fraction': score})
bad_score = lower_body_difference(bad_compression, bad_compression)
check('negative control: old compressed sit is rejected', not bad_score > .25, {'changed_fraction': bad_score})

old_blink = root / 'assets' / 'fix-sit-blink' / 'regression' / 'old-1.0-ghost-eyes.png'
if old_blink.exists():
    metrics = eye_metrics(Image.open(old_blink).convert('RGBA'), image_offset=(10, 76))
    check('negative control: genuine 1.0 ghost-eye screenshot is rejected', not is_closed(metrics), metrics)
else:
    raise FileNotFoundError('The genuine 1.0 screenshot is required for the regression control.')

report = {'passed': sum(x['passed'] for x in results), 'failed': sum(not x['passed'] for x in results), 'checks': results}
(directory / 'visual-checks.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
for item in results:
    print(('PASS ' if item['passed'] else 'FAIL ') + item['name'])
print(f"RESULT {report['passed']} passed, {report['failed']} failed")
raise SystemExit(1 if report['failed'] else 0)
