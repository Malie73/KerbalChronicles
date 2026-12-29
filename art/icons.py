#!/usr/bin/env python3
"""Draws the icon set as SVG. White lines plus a soft fill, so the mod can tint them with the agency colour.

Export each SVG as a 128 px PNG with white (not black) transparent pixels, otherwise small sizes look muddy (whiten.py does that)."""
import pathlib
H = pathlib.Path(__file__).parent; (H / 'svg').mkdir(exist_ok=True)
F = 'fill="#fff" fill-opacity=".26" stroke="none"'      # soft fill
V = 'fill="#fff" stroke="none"'                          # solid
I = {
 # open book with a flight arc rising out of it: the chronicle itself
 'museum': f'<path {F} d="M32 54C26 48 17 46 7 47V27c10-1 19 1 25 7 6-6 15-8 25-7v20c-10-1-19 1-25 7z"/><path d="M32 54C26 48 17 46 7 47V27c10-1 19 1 25 7 6-6 15-8 25-7v20c-10-1-19 1-25 7zM32 34v20"/><path d="M17 19C22 9 33 6 43 11" stroke-dasharray="1 6.4"/><path {V} d="M50 5l2.3 5.6 6 .4-4.600 3.900 1.500 5.900-5.200-3.200-5.100 3.200 1.500-5.900-4.700-3.900 6-.4z"/>',
 'zeitleiste': f'<path {F} d="M8 47Q21-7 34 47z"/><path d="M8 47Q21-7 34 47"/><path d="M34 47q9-31 18 0"/><path d="M5 55h54" stroke-dasharray="7 6"/><circle {V} cx="8" cy="47" r="3.600"/><circle {V} cx="34" cy="47" r="3.600"/><circle {V} cx="52" cy="47" r="3.600"/>',
 'pokal': f'<path {F} d="M19 9h26v14c0 9-5 15-13 15s-13-6-13-15z"/><path d="M19 9h26v14c0 9-5 15-13 15s-13-6-13-15z"/><path d="M19 14H9c0 9 3 14 11 15M45 14h10c0 9-3 14-11 15M32 38v10M21 55h22M25 55c0-4 3-7 7-7s7 3 7 7"/>',
 'rakete': f'<g transform="rotate(42 32 32)"><path {F} d="M32 3c8 7 11 16 11 25v15H21V28c0-9 3-18 11-25z"/><path d="M32 3c8 7 11 16 11 25v15H21V28c0-9 3-18 11-25z"/><path d="M21 30l-9 10v10l9-6M43 30l9 10v10l-9-6"/><circle cx="32" cy="24" r="4.800"/><path d="M27 51v5M32 51v11M37 51v5"/></g>',
 'crew': f'<circle {F} cx="32" cy="29" r="22"/><circle cx="32" cy="29" r="22"/><rect x="17" y="19" width="30" height="19" rx="9.500"/><path d="M23 26c2-2 4-3 7-3"/><path d="M15 47c-3 3-5 6-6 11h46c-1-5-3-8-6-11"/>',
 'funk': f'<path {F} d="M32 27l11 31H21z"/><path d="M32 27L20 59M32 27l12 32M24.500 47h15"/><circle {V} cx="32" cy="21" r="4.600"/><path d="M22 30c-5-5-5-14 0-19M42 30c5-5 5-14 0-19M14 36C6 27 6 13 14 5M50 36c8-9 8-23 0-31"/>',
 'mond': f'<path {F} d="M4 58C8 44 19 37 32 37s24 7 28 21z"/><path d="M4 58C8 44 19 37 32 37s24 7 28 21"/><path d="M33 37V8"/><path {F} d="M33 9c7-4 12 4 20 0v14c-8 4-13-4-20 0z"/><path d="M33 9c7-4 12 4 20 0v14c-8 4-13-4-20 0"/><circle cx="21" cy="51" r="3.200"/><path d="M39 50h7"/>',
 'flugzeug': f'<g transform="rotate(40 32 32)"><path {F} d="M32 4c3 3 4 7 4 12v8l23 14v6l-23-6v12l7 5v5l-11-3-11 3v-5l7-5V38L5 44v-6l23-14v-8c0-5 1-9 4-12z"/><path d="M32 4c3 3 4 7 4 12v8l23 14v6l-23-6v12l7 5v5l-11-3-11 3v-5l7-5V38L5 44v-6l23-14v-8c0-5 1-9 4-12z"/></g>',
 'uhr': f'<circle {F} cx="32" cy="35" r="22"/><circle cx="32" cy="35" r="22"/><path d="M32 22v13l8 6M26 5h12M32 5v8M50 14l4 4"/>',
 'auftrag': f'<rect {F} x="12" y="12" width="40" height="47" rx="5"/><path d="M23 12h-6a5 5 0 0 0-5 5v37a5 5 0 0 0 5 5h30a5 5 0 0 0 5-5V17a5 5 0 0 0-5-5h-6"/><rect x="23" y="6" width="18" height="12" rx="4"/><path d="M22 38l7 7 13-15"/>',
 'medaille': f'<path d="M20 5l9 20M44 5l-9 20M31 5l4 9"/><circle {F} cx="32" cy="42" r="17"/><circle cx="32" cy="42" r="17"/><path {V} d="M32 32l3 6.400 7 .8-5.200 4.800 1.400 7-6.200-3.500-6.200 3.500 1.400-7-5.200-4.800 7-.8z"/>',
 'stift': f'<path {F} d="M42 9l13 13-31 31-17 4 4-17z"/><path d="M42 9l13 13-31 31-17 4 4-17zM34 17l13 13"/>',
 'stern': f'<path {V} d="M32 4l8.300 18.500 20.200 2.100-15.100 13.500 4.300 19.900L32 47.800 14.300 58l4.300-19.900L3.500 24.600l20.200-2.100z"/>',
}
I['fluege'] = I['flugzeug']
for n, p in I.items():
    w = 6 if n == 'stift' else 4.6
    (H / f'svg/{n}.svg').write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="128" height="128" fill="none" stroke="#fff" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round">{p}</svg>\n')
# toolbar button: same book on a coloured badge
(H / 'svg/knopf.svg').write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" width="128" height="128"><defs><linearGradient id="g" x2=".3" y2="1"><stop stop-color="#3a5f9e"/><stop offset="1" stop-color="#172647"/></linearGradient></defs><rect x="2" y="2" width="60" height="60" rx="13" fill="url(#g)"/><g transform="translate(7.500 7.500) scale(.765)" fill="none" stroke="#fdeccb" stroke-width="5" stroke-linecap="round" stroke-linejoin="round">{I["museum"].replace("#fff","#fdeccb")}</g></svg>\n')
print(len(I) + 1, 'icons')
