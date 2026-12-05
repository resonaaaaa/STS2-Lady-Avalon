import json
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
for language, awakening, flower in [('zhs', '梦醒', '落花'), ('eng', 'Awakening', 'Falling Flower')]:
    cards = json.loads((root / 'LadyAvalon' / 'localization' / language / 'cards.json').read_text(encoding='utf-8'))
    for key, text in cards.items():
        if not key.endswith('.description'):
            continue
        assert not re.search(r'\{\[[^\]]+\]', text), key
        if flower in text:
            assert f'[blue][b]{flower}[/b][/blue]' in text, key
        if awakening in text:
            assert f'[purple][b]{awakening}[/b][/purple]' in text, key
        stack = []
        for close, tag in re.findall(r'\[(/?)(purple|blue|b)\]', text):
            if close:
                assert stack and stack.pop() == tag, key
            else:
                stack.append(tag)
        assert not stack, key
    assert f'[purple][b]{awakening}[/b][/purple]' == cards['LADY_AVALON_MECHANIC_AWAKENING']
    assert f'[blue][b]{flower}[/b][/blue]' == cards['LADY_AVALON_MECHANIC_FALLING_FLOWER']
    print(f'PASS {language}: distinct keyword colors and balanced native text tags')
