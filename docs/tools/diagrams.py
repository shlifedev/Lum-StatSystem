"""Draws the documentation diagrams in the style of the Stat Graph window.

Run from docs/:  python3 tools/diagrams.py
"""
import math
import os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "src", "assets")
FONT = "Inter, 'Helvetica Neue', Helvetica, Arial, sans-serif"
CANVAS = "#2b2b2b"
PANEL = "#383838"
HEAD = "#4d4d4d"
LINE = "#232323"
BAR = "#3c3c3c"
TEXT = "#d2d2d2"
MUTED = "#a0a0a0"
FIELD = "#2a2a2a"
RED = "#ff878d"
GREEN = "#81e4bf"
ORANGE = "#ffbe77"
BLUE = "#91c7f5"
YELLOW = "#d8d382"
PURPLE = "#cdafff"
ROW = 26
HEADH = 40
FINALH = 34


def esc(value):
    return str(value).replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")


def text(x, y, value, size=12, fill=TEXT, weight=None, anchor=None, extra=""):
    attrs = f'x="{x}" y="{y}" font-size="{size}" fill="{fill}"'
    if weight:
        attrs += f' font-weight="{weight}"'
    if anchor:
        attrs += f' text-anchor="{anchor}"'
    return f"<text {attrs}{extra}>{esc(value)}</text>"


def node_height(rows, final):
    return HEADH + ROW * len(rows) + (FINALH if final else 0)


def node(x, y, w, name, ident, tint, rows=(), final=None, selected=False, dashed=False, badge=None):
    """rows: (label, value, color). final: (label, value, color)."""
    h = node_height(rows, final)
    border = TEXT if selected else (tint if dashed else LINE)
    dash = ' stroke-dasharray="6 4"' if dashed else ""
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="4" fill="{PANEL}" stroke="{border}"{dash}/>']
    out.append(f'<rect x="{x + 0.5}" y="{y + 0.5}" width="{w - 1}" height="{HEADH}" fill="{HEAD}"/>')
    out.append(f'<rect x="{x + 0.5}" y="{y + 0.5}" width="{w - 1}" height="3" fill="{tint}"/>')
    out.append(text(x + 11, y + 21, name, 13.5, TEXT, 700))
    out.append(text(x + 11, y + 34, ident, 10.5, MUTED))
    if badge:
        out.append(text(x + w - 11, y + 22, badge[0], 10.5, badge[1], 700, "end"))
    cy = y + HEADH
    for label, value, color in rows:
        out.append(text(x + 11, cy + 17, label, 12, TEXT))
        out.append(text(x + w - 11, cy + 17.5, value, 12.5, color or TEXT, 700, "end"))
        cy += ROW
    if final:
        out.append(f'<path d="M{x + 1} {cy + 0.5} H{x + w - 1}" stroke="{FIELD}"/>')
        out.append(text(x + 11, cy + 22, final[0], 12, TEXT))
        out.append(text(x + w - 11, cy + 24, final[1], 18, final[2], 700, "end"))
    return "\n".join(out)


def wire(x1, y1, x2, y2, color, width=2):
    mid = (x1 + x2) / 2
    return f'<path d="M{x1} {y1} H{mid} V{y2} H{x2}" fill="none" stroke="{color}" stroke-width="{width}"/>'


def chip(cx, cy, value, color, w=None, size=11):
    w = w or round(len(value) * size * 0.58 + 16)
    return (f'<rect x="{cx - w / 2}" y="{cy - 10}" width="{w}" height="20" rx="3" fill="{CANVAS}" stroke="{color}"/>'
            + text(cx, cy + 4, value, size, color, 700, "middle"))


def formula(cx, y, parts, size=11.5):
    """Formula above a node. parts: (text, color or None)."""
    spans = "".join(f'<tspan fill="{color or TEXT}">{esc(value)}</tspan>' for value, color in parts)
    return f'<text x="{cx}" y="{y}" font-size="{size}" font-weight="700" text-anchor="middle" xml:space="preserve">{spans}</text>'


def port(x, y, color):
    return (f'<circle cx="{x}" cy="{y}" r="7" fill="{color}" stroke="{CANVAS}" stroke-width="2"/>')


def dot(x, y, color):
    return f'<circle cx="{x}" cy="{y}" r="5" fill="{color}" stroke="{LINE}"/>'


def arrow(x1, y1, x2, y2, color=MUTED):
    return f'<path d="M{x1} {y1} L{x2} {y2}" fill="none" stroke="{color}" stroke-width="1.5" marker-end="url(#arrow)"/>'


def badge(x, y, value):
    return (f'<circle cx="{x}" cy="{y}" r="10" fill="#ffffff"/>'
            + text(x, y + 4, value, 11.5, "#1b1b1b", 700, "middle"))


def save(name, w, h, body):
    doc = f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {w} {h}" width="{w}" height="{h}" font-family="{FONT}">
<defs>
<marker id="arrow" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto"><path d="M0 0 10 5 0 10z" fill="{MUTED}"/></marker>
</defs>
<rect x="0.5" y="0.5" width="{w - 1}" height="{h - 1}" rx="6" fill="{CANVAS}" stroke="{LINE}"/>
{body}
</svg>
'''
    with open(f"{OUT}/{name}.svg", "w") as f:
        f.write(doc)


def panel(x, y, w, h, title, note=None, pill=None):
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="4" fill="{PANEL}" stroke="{LINE}"/>']
    out.append(f'<path d="M{x + 0.5} {y + 30.5} V{y + 4.5} a4 4 0 0 1 4 -4 H{x + w - 4.5} a4 4 0 0 1 4 4 V{y + 30.5} Z" fill="{BAR}"/>')
    out.append(f'<path d="M{x} {y + 30.5} H{x + w}" stroke="{LINE}"/>')
    out.append(text(x + 11, y + 20, title, 12.5, TEXT, 700))
    if note:
        out.append(text(x + w - 11, y + 20, note, 11, MUTED, None, "end"))
    if pill:
        pw = round(len(pill) * 6.6 + 16)
        px = x + 11 + len(title) * 7.3 + 6
        out.append(f'<rect x="{px}" y="{y + 7}" width="{pw}" height="17" rx="8.5" fill="{HEAD}"/>')
        out.append(text(px + pw / 2, y + 19.5, pill, 11, TEXT, 700, "middle"))
    return "\n".join(out)


def list_rows(x, y, w, rows):
    """rows: (label, value, color, big)."""
    out = []
    cy = y
    for label, value, color, big in rows:
        height = FINALH if big else ROW
        if big:
            out.append(f'<path d="M{x + 1} {cy + 0.5} H{x + w - 1}" stroke="{FIELD}"/>')
            out.append(text(x + 11, cy + 22, label, 12, TEXT))
            out.append(text(x + w - 11, cy + 24, value, 18, color, 700, "end"))
        else:
            out.append(text(x + 11, cy + 17, label, 12, TEXT))
            out.append(text(x + w - 11, cy + 17.5, value, 12.5, color or TEXT, 700, "end"))
        cy += height
    return "\n".join(out)


# ---------------------------------------------------------------- window
BUTTON = "#585858"
SOFT = "#bdbdbd"


def simulation_node(x, y, w, name, ident, tint, base, rows=(), final=None, selected=False):
    """A node as the window draws it in Simulation mode. rows: (label, value, color)."""
    derived = bool(rows)
    h = 70 + 24 * len(rows) + (30 if derived else 0)
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="4" fill="{PANEL}" stroke="{TEXT if selected else LINE}"/>']
    out.append(f'<rect x="{x + 0.5}" y="{y + 0.5}" width="{w - 1}" height="40" fill="{HEAD}"/>')
    out.append(f'<rect x="{x + 0.5}" y="{y + 0.5}" width="{w - 1}" height="3" fill="{tint}"/>')
    out.append(text(x + 10, y + 21, name, 12.5, TEXT, 700))
    out.append(text(x + 10, y + 34, ident, 10, SOFT))
    bx = x + w - 112
    if derived:
        out.append(text(x + 10, y + 59, "Base", 11, TEXT))
    out.append(f'<rect x="{bx}" y="{y + 45}" width="20" height="20" rx="2" fill="{BUTTON}"/>')
    out.append(f'<rect x="{bx + 24}" y="{y + 45}" width="56" height="20" rx="2" fill="{FIELD}" stroke="#212121"/>')
    out.append(f'<rect x="{bx + 84}" y="{y + 45}" width="20" height="20" rx="2" fill="{BUTTON}"/>')
    out.append(text(bx + 10, y + 59, "−", 12, TEXT, None, "middle"))
    out.append(text(bx + 52, y + 59.5, base, 12, TEXT, None, "middle"))
    out.append(text(bx + 94, y + 59, "+", 12, TEXT, None, "middle"))
    cy = y + 70
    for label, value, color in rows:
        out.append(text(x + 12, cy + 16, label, 11, TEXT))
        out.append(text(x + w - 10, cy + 16, value, 12, color, 700, "end"))
        out.append(f'<circle cx="{x}" cy="{cy + 12}" r="5" fill="{color}" stroke="{LINE}"/>')
        cy += 24
    if final:
        out.append(f'<path d="M{x + 1} {cy + 0.5} H{x + w - 1}" stroke="{FIELD}"/>')
        out.append(text(x + 10, cy + 20, "Final", 11, TEXT))
        out.append(text(x + w - 10, cy + 22, final, 17, tint, 700, "end"))
    out.append(f'<circle cx="{x + w}" cy="{y + h / 2}" r="8" fill="{tint}" stroke="{CANVAS}" stroke-width="2"/>')
    out.append(text(x + w, y + h / 2 + 4, "+", 12, LINE, 700, "middle"))
    return "\n".join(out)


def window_chrome(h, source, groups, details, relations, status):
    """Toolbar, stat list and status bar. groups: (category, [stat names])."""
    b = [f'<rect x="160" y="34" width="640" height="{h - 60}" fill="#222c33"/>']
    # Toolbar
    b.append(f'<rect width="800" height="34" fill="{BAR}"/><path d="M0 34.5 H800" stroke="{LINE}"/>')
    b.append(f'<rect x="7" y="4" width="58" height="26" rx="3" fill="{CANVAS}"/>')
    b.append(f'<rect x="9" y="6" width="28" height="22" rx="2" fill="{BUTTON}"/>')
    b.append(f'<rect x="71" y="5" width="30" height="24" rx="2" fill="{BUTTON}"/>')
    b.append(f'<path stroke="{TEXT}" stroke-width="1.4" fill="none" d="M16 15h4v4h-4z M26 10h4v4h-4z M26 20h4v4h-4z M20 17h3 M26 12h-3v10h3 M44 10v14h14 M47 20l4-5 3 2 4-6 M79 11h14v12H79z M84 11v12"/>')
    b.append(f'<rect x="107" y="4" width="140" height="26" rx="3" fill="{CANVAS}"/>')
    b.append(text(135, 21, "View", 11.5, TEXT, None, "middle"))
    b.append(f'<rect x="162" y="6" width="83" height="22" rx="2" fill="{BUTTON}"/>')
    b.append(text(203, 21, "Simulation", 11.5, "#ffffff", 700, "middle"))
    b.append(f'<path stroke="{TEXT}" stroke-width="1.5" fill="none" stroke-linejoin="round" stroke-linecap="round" d="M263 10l-4 4 4 4 M259 14h9a5 5 0 0 1 0 10h-5"/>')
    b.append(text(515, 21, "ID", 11.5, TEXT, 700))
    b.append(f'<path stroke="{TEXT}" stroke-width="1.4" fill="none" d="M552 12h7 M552 17h5 M552 22h3 M563 10v14m-3-3 3 3 3-3 M583 11v12 M597 11v12 M586 17h8m-3-3 3 3-3 3 M615 10h5v5h-5z M624 10h5v5h-5z M615 19h5v5h-5z M624 19h5v5h-5z"/>')
    b.append(text(645, 21, "−", 14))
    b.append(text(659, 21, "100%", 11.5))
    b.append(text(700, 21, "+", 14))
    b.append(f'<path stroke="{TEXT}" stroke-width="1.5" fill="none" stroke-linejoin="round" stroke-linecap="round" d="M725 15v-5h5 M734 10h5v5 M739 19v5h-5 M730 24h-5v-5 M773 15a6.3 6.3 0 1 0 0 4 M773 10v5h-5"/>')
    b.append(f'<rect y="35" width="800" height="21" fill="{CANVAS}"/><path d="M0 56.5 H800" stroke="{LINE}"/>')
    b.append(text(9, 49, "Simulation only", 11, TEXT, 700))
    b.append(text(110, 49, "Changes stay in this window and never modify the source data.", 11))
    # Stat list
    b.append(f'<path d="M160.5 56 V{h - 26}" stroke="{LINE}"/>')
    b.append('<g transform="translate(0 22)">')
    b.append(f'<rect x="8" y="42" width="144" height="22" rx="3" fill="#515151" stroke="#303030"/>')
    b.append(text(16, 57, source, 11))
    b.append(f'<path d="M138 51 l4 4 l4 -4" fill="none" stroke="{TEXT}" stroke-width="1.3"/>')
    b.append(f'<rect x="8" y="72" width="144" height="20" rx="3" fill="{FIELD}" stroke="#212121"/>')
    b.append(f'<circle cx="19" cy="81.5" r="3.5" fill="none" stroke="{MUTED}" stroke-width="1.2"/><path d="M21.5 84 l3 3" stroke="{MUTED}" stroke-width="1.2"/>')
    b.append(f'<rect x="6" y="98" width="148" height="24" rx="2" fill="{CANVAS}"/>')
    b.append(f'<rect x="8" y="100" width="72" height="20" rx="2" fill="{BUTTON}"/>')
    b.append(text(44, 114, "Overview", 11.5, "#ffffff", 700, "middle"))
    b.append(text(116, 114, "Groups", 11.5, TEXT, None, "middle"))
    y = 126
    for category, names in groups:
        b.append(f'<rect x="0" y="{y}" width="160" height="20" fill="{HEAD}"/>')
        b.append(text(8, y + 14, "▾  " + category, 10.5, SOFT, 700))
        y += 20
        for name in names:
            b.append(text(19, y + 16, name, 11.5))
            y += 24
    b.append("</g>")
    top = h - 112
    b.append(f'<path d="M0 {top + 0.5} H160" stroke="{LINE}"/>')
    for row, line in enumerate(details):
        b.append(text(9, top + 18 + 15 * row, line, 11, SOFT))
    b.append(f'<rect x="6" y="{h - 54}" width="72" height="22" rx="2" fill="{BUTTON}"/>')
    b.append(f'<rect x="80" y="{h - 54}" width="74" height="22" rx="2" fill="{BUTTON}"/>')
    b.append(text(42, h - 39, relations[0], 10.5, TEXT, None, "middle"))
    b.append(text(117, h - 39, relations[1], 10.5, TEXT, None, "middle"))
    # Status bar
    b.append(f'<rect x="0" y="{h - 26}" width="800" height="26" fill="{BAR}"/><path d="M0 {h - 25.5} H800" stroke="{LINE}"/>')
    b.append(text(9, h - 9, status, 10.5, SOFT))
    return "\n".join(b)


def save_window(name, h, body):
    doc = f"""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 800 {h}" width="800" height="{h}" font-family="{FONT}">
<defs><clipPath id="window"><rect width="800" height="{h}" rx="8"/></clipPath></defs>
<g clip-path="url(#window)">
<rect width="800" height="{h}" fill="{PANEL}"/>
{body}
</g>
</svg>
"""
    with open(f"{OUT}/{name}.svg", "w") as f:
        f.write(doc)


SIMULATION_STATUS = "Overview  ·  Right-click to add a node  ·  Drag + to link  ·  Right-click a dashed link to delete it"


def window_label(cx, cy, value, color, w=62):
    return (f'<rect x="{cx - w / 2}" y="{cy - 9.5}" width="{w}" height="19" rx="3" fill="{CANVAS}" stroke="{color}"/>'
            + text(cx, cy + 4, value, 10.5, color, 700, "middle"))


def stat_graph_window():
    """The built-in sample, with numbered callouts for the Stat Graph guide."""
    h = 430
    b = [window_chrome(h, "Sample · Power System", [("Inputs", ["Cells", "Efficiency"]), ("Outputs", ["Power", "Range"])],
                       ["Power", "power", "Base 50   Range 0 to ∞"], ("Inputs 2", "Outputs 1"), SIMULATION_STATUS)]
    b.append(wire(296, 145, 375, 212, RED))
    b.append(wire(296, 285, 375, 236, GREEN))
    b.append(wire(535, 204, 625, 224, ORANGE))
    b.append(window_label(335, 178.5, "+10 per 1", RED))
    b.append(window_label(335, 260.5, "+1% per 1", GREEN))
    b.append(window_label(580, 214, "+2 per 3", ORANGE, 58))
    b.append(simulation_node(176, 110, 120, "Cells", "cells", RED, "4"))
    b.append(simulation_node(176, 250, 120, "Efficiency", "efficiency", GREEN, "20"))
    b.append(formula(455, 104, [("(50 + 40) × (1 + 20%)", None)], 11))
    b.append(formula(455, 119, [("→ 108", None)], 11))
    b.append(simulation_node(375, 130, 160, "Power", "power", ORANGE, "50",
                          [("Cells", "+40", RED), ("Efficiency", "+20%", GREEN)], "108", selected=True))
    b.append(formula(705, 131, [("0 + 72 → 72", None)], 11))
    b.append(simulation_node(625, 142, 160, "Range", "range", BLUE, "0", [("Power", "+72", ORANGE)], "72"))
    for value, (x, y) in enumerate([(152, 64), (246, 8), (169, 165), (580, 190), (366, 100)], 1):
        b.append(f'<circle cx="{x}" cy="{y}" r="9.5" fill="#ffffff"/>' + text(x, y + 4, value, 11.5, "#0b1020", 700, "middle"))
    save_window("stat-graph-window", h, "\n".join(b))


def overview():
    """The guides' own registry opened in the window: the picture on the home page."""
    h = 470
    b = [window_chrome(h, "Hero", [("Attributes", ["Strength", "Vitality"]), ("Combat", ["Attack", "Max HP", "HP Regen"])],
                       ["Attack", "atk", "Base 5   Range 0 to ∞"], ("Inputs 1", "Outputs 1"), SIMULATION_STATUS)]
    b.append(wire(296, 135, 366, 160, RED))
    b.append(wire(296, 135, 366, 346, RED))
    b.append(wire(296, 355, 366, 370, ORANGE))
    b.append(wire(516, 338, 630, 362, BLUE))
    b.append(window_label(331, 147.5, "+2 per 1", RED))
    b.append(window_label(331, 210, "+5% per 5", RED, 64))
    b.append(window_label(331, 362.5, "+10 per 1", ORANGE))
    b.append(window_label(573, 350, "+1 per 50", BLUE, 66))
    b.append(simulation_node(176, 100, 120, "Strength", "str", RED, "10"))
    b.append(simulation_node(176, 320, 120, "Vitality", "vit", ORANGE, "10"))
    b.append(formula(441, 70, [("5 + 20 → 25", None)], 11))
    b.append(simulation_node(366, 78, 150, "Attack", "atk", GREEN, "5", [("Strength", "+20", RED)], "25", selected=True))
    b.append(formula(441, 238, [("(50 + 100) × (1 + 10%)", None)], 11))
    b.append(formula(441, 253, [("→ 165", None)], 11))
    b.append(simulation_node(366, 264, 150, "Max HP", "hp", BLUE, "50",
                          [("Strength", "+10%", RED), ("Vitality", "+100", ORANGE)], "165"))
    b.append(formula(705, 269, [("1 + 3 → 4", None)], 11))
    b.append(simulation_node(630, 280, 150, "HP Regen", "regen", YELLOW, "1", [("Max HP", "+3", BLUE)], "4"))
    save_window("diagram-overview", h, "\n".join(b))


# ---------------------------------------------------------------- lifecycle
def lifecycle():
    b = []
    xs = [14 + 152 * i for i in range(5)]
    w = 136
    b.append(f'<rect x="{xs[0]}" y="14" width="{xs[2] + w - xs[0]}" height="22" rx="3" fill="{HEAD}"/>')
    b.append(text(xs[0] + 10, 29, "StatRegistry · once", 11, TEXT, 700))
    b.append(f'<rect x="{xs[3]}" y="14" width="{xs[4] + w - xs[3]}" height="22" rx="3" fill="{HEAD}"/>')
    b.append(text(xs[3] + 10, 29, "StatCollection · per instance", 11, TEXT, 700))
    steps = [
        ("Register", "str 10, atk 5", BLUE, None),
        ("AddScaling", "str → atk, +2 per 1", BLUE, None),
        ("Freeze", "lock and sort", BLUE, None),
        ("SetBase", "str = 12", ORANGE, None),
        ("Get", "atk", ORANGE, "29"),
    ]
    y = 48
    for x, (name, note, tint, value) in zip(xs, steps):
        b.append(f'<rect x="{x}" y="{y}" width="{w}" height="72" rx="4" fill="{PANEL}" stroke="{LINE}"/>')
        b.append(f'<rect x="{x + 0.5}" y="{y + 0.5}" width="{w - 1}" height="34" fill="{HEAD}"/>')
        b.append(f'<rect x="{x + 0.5}" y="{y + 0.5}" width="{w - 1}" height="3" fill="{tint}"/>')
        b.append(text(x + 11, y + 23, name, 13.5, TEXT, 700))
        b.append(text(x + 11, y + 58, note, 11.5, TEXT))
        if value:
            b.append(text(x + w - 11, y + 60, value, 18, GREEN, 700, "end"))
    for x in xs[:-1]:
        b.append(arrow(x + w + 2, y + 36, x + 150, y + 36))
    save("diagram-lifecycle", 780, 134, "\n".join(b))


# ---------------------------------------------------------------- scaling
def scaling():
    b = []
    # Wires first, so they sit under the nodes
    b.append(wire(174, 97, 300, 121, RED))
    b.append(wire(174, 97, 300, 311, RED))
    b.append(wire(174, 327, 300, 337, ORANGE))
    b.append(wire(490, 308, 586, 329, BLUE))
    b.append(chip(237, 109, "+2 per 1", RED))
    b.append(chip(237, 204, "+5% per 5", RED))
    b.append(chip(237, 332, "+10 per 1", ORANGE))
    b.append(chip(538, 318.5, "+1 per 50", BLUE))

    b.append(node(24, 62, 150, "Strength", "str", RED, [("Base", "10", None)]))
    b.append(node(24, 292, 150, "Vitality", "vit", ORANGE, [("Base", "10", None)]))
    b.append(formula(395, 32, [("Base + ", None), ("Strength × 2", RED)]))
    b.append(node(300, 42, 190, "Attack", "atk", GREEN, [("Base", "5", None), ("Strength", "+20", RED)], ("Final", "25", GREEN)))
    b.append(formula(395, 206, [("(Base + ", None), ("Vitality × 10", ORANGE), (")", None)]))
    b.append(formula(395, 222, [("× (1 + ", None), ("trunc(Strength ÷ 5) × 5%", RED), (")", None)]))
    b.append(node(300, 232, 190, "Max HP", "hp", BLUE,
                  [("Base", "50", None), ("Strength", "+10%", RED), ("Vitality", "+100", ORANGE)], ("Final", "165", BLUE)))
    b.append(formula(676, 240, [("Base + ", None), ("trunc(Max HP ÷ 50) × 1", BLUE)]))
    b.append(node(586, 250, 180, "HP Regen", "regen", YELLOW, [("Base", "1", None), ("Max HP", "+3", BLUE)], ("Final", "4", YELLOW)))

    b.append(port(174, 97, RED))
    b.append(port(174, 327, ORANGE))
    b.append(port(490, 308, BLUE))
    b.append(dot(300, 121, RED))
    b.append(dot(300, 311, RED))
    b.append(dot(300, 337, ORANGE))
    b.append(dot(586, 329, BLUE))

    for value, (x, y) in enumerate([(24, 62), (24, 292), (290, 54), (290, 244), (576, 262)], 1):
        b.append(badge(x, y, value))
    save("diagram-scaling", 790, 404, "\n".join(b))


# ---------------------------------------------------------------- pipeline
def pipeline():
    b = []
    w = 96
    xs = [12 + 113 * i for i in range(7)]
    stages = [
        ("Base", "5", None, False),
        ("Flat", "40", "5 + 35", False),
        ("Percent", "60", "40 × 1.50", False),
        ("Multiply", "72", "60 × 1.2", False),
        ("Diminishing", "72", "no input", True),
        ("Override", "72", "no input", True),
        ("Min · Max", "72", "within bounds", False),
    ]
    inputs = {
        1: [("Strength +20", RED), ("sword +15", TEXT)],
        2: [("ring +25%", TEXT), ("war-cry +25%", TEXT)],
        3: [("berserk ×1.2", TEXT)],
    }
    top = 76
    for index, (name, value, note, skipped) in enumerate(stages):
        x = xs[index]
        cx = x + w / 2
        opacity = ' opacity="0.45"' if skipped else ""
        tint = MUTED if index == 0 else BLUE
        g = [f"<g{opacity}>"]
        g.append(f'<rect x="{x}" y="{top}" width="{w}" height="72" rx="4" fill="{PANEL}" stroke="{LINE}"/>')
        g.append(f'<rect x="{x + 0.5}" y="{top + 0.5}" width="{w - 1}" height="32" fill="{HEAD}"/>')
        g.append(f'<rect x="{x + 0.5}" y="{top + 0.5}" width="{w - 1}" height="3" fill="{tint}"/>')
        g.append(text(cx, top + 22, name, 12.5, TEXT, 700, "middle"))
        last = index == len(stages) - 1
        g.append(text(cx, top + 59, value, 19, GREEN if last else TEXT, 700, "middle"))
        if note:
            g.append(text(cx, top + 92, note, 11, MUTED, None, "middle"))
        g.append("</g>")
        b.append("\n".join(g))
        if index < len(stages) - 1:
            b.append(arrow(x + w + 2, top + 36, xs[index + 1] - 2, top + 36))
        chips = inputs.get(index, [])
        for row, (label, color) in enumerate(chips):
            cy = 50 - 26 * (len(chips) - 1 - row)
            b.append(chip(cx, cy, label, color, 100, 10.5))
        if chips:
            b.append(f'<path d="M{cx} 61 V{top - 1}" stroke="{MUTED}" stroke-width="1.5"/>')
    b.append(text(xs[6] + w / 2, top + 92 + 16, "Get(atk)", 11, MUTED, None, "middle"))
    # Stages that drop fractions
    b.append(f'<path d="M{xs[2]} 184 V190 H{xs[4] + w} V184" fill="none" stroke="{ORANGE}" stroke-width="1.5"/>')
    b.append(text((xs[2] + xs[4] + w) / 2, 210, "fractions are dropped at the end of each of these stages", 11.5, ORANGE, None, "middle"))
    save("diagram-pipeline", 800, 226, "\n".join(b))


# ---------------------------------------------------------------- diminishing
def diminishing():
    def px(a):
        return 70 + a * (660 / 250)

    def py(d):
        return 240 - d * (200 / 75)

    b = []
    for d in (25, 50):
        b.append(f'<path d="M70 {py(d):.1f} H730" stroke="#3a3a3a"/>')
    b.append(f'<path d="M70 40 H730" stroke="{ORANGE}" stroke-width="1.5" stroke-dasharray="6 5"/>')
    b.append(text(730, 30, "value before this stage = 75", 11.5, ORANGE, None, "end"))
    b.append(f'<path d="M70 30 V240 H740" fill="none" stroke="{MUTED}" stroke-width="1.5"/>')
    for d in (0, 25, 50, 75):
        b.append(text(60, py(d) + 4, d, 11.5, MUTED, None, "end"))
    for a in (0, 50, 100, 150, 200, 250):
        b.append(text(px(a), 260, a, 11.5, MUTED, None, "middle"))
        if a:
            b.append(f'<path d="M{px(a)} 240 V245" stroke="{MUTED}" stroke-width="1.5"/>')
    b.append(text(400, 286, "Agility — each point adds 0.02 to k", 11.5, MUTED, None, "middle"))
    b.append(text(22, 140, "Get(dodge)", 11.5, MUTED, None, "middle", ' transform="rotate(-90 22 140)"'))
    points = " L".join(f"{px(a):.1f} {py(75 * (1 - math.exp(-0.02 * a))):.1f}" for a in range(0, 251, 5))
    b.append(f'<path d="M{points}" fill="none" stroke="{GREEN}" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"/>')
    offsets = {10: (12, 12, "start"), 25: (12, 12, "start"), 50: (12, 12, "start"), 100: (8, 22, "start"), 200: (0, 24, "middle")}
    for a, (dx, dy, anchor) in offsets.items():
        value = 75 * (1 - math.exp(-0.02 * a))
        b.append(f'<circle cx="{px(a):.1f}" cy="{py(value):.1f}" r="4.5" fill="{CANVAS}" stroke="{GREEN}" stroke-width="2.5"/>')
        b.append(text(round(px(a) + dx, 1), round(py(value) + dy, 1), int(value), 13.5, GREEN, 700, anchor))
    save("diagram-diminishing", 760, 300, "\n".join(b))


# ---------------------------------------------------------------- sources
def slot_table(x, y, w, rows):
    """rows: (source, stat, op, amount, state) — state: None | 'removed' | 'added'."""
    h = 24 + 28 * len(rows) + 8
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="4" fill="{PANEL}" stroke="{LINE}"/>']
    out.append(f'<path d="M{x + 0.5} {y + 24.5} V{y + 4.5} a4 4 0 0 1 4 -4 H{x + w - 4.5} a4 4 0 0 1 4 4 V{y + 24.5} Z" fill="{HEAD}"/>')
    cols = [x + 12, x + 122, x + 176]
    for cx, label in zip(cols, ("Source", "Stat", "Op")):
        out.append(text(cx, y + 16.5, label, 10.5, "#bdbdbd", 700))
    out.append(text(x + w - 12, y + 16.5, "Amount", 10.5, "#bdbdbd", 700, "end"))
    cy = y + 28
    for source, stat, op, amount, state in rows:
        color = TEXT
        if state == "removed":
            color = RED
            out.append(f'<rect x="{x + 4}" y="{cy}" width="{w - 8}" height="26" rx="3" fill="#4a3536"/>')
        elif state == "added":
            color = GREEN
            out.append(f'<rect x="{x + 4}" y="{cy}" width="{w - 8}" height="26" rx="3" fill="#384c46"/>')
        for cx, value in zip(cols, (source, stat, op)):
            out.append(text(cx, cy + 17.5, value, 12, color))
        out.append(text(x + w - 12, cy + 17.5, amount, 12.5, color, 700, "end"))
        if state == "removed":
            out.append(f'<path d="M{x + 10} {cy + 13.5} H{x + w - 10}" stroke="{RED}" stroke-width="1.2"/>')
        cy += 28
    return "\n".join(out), h


def sources():
    b = []
    b.append(text(400, 28, 'hero.ApplyModifiers(axe, removeSource: "weapon")', 12.5, TEXT, 700, "middle"))
    before, hb = slot_table(16, 48, 320, [("weapon", "atk", "Flat", "+15", "removed"), ("war-cry", "atk", "Percent", "+25", None)])
    after, ha = slot_table(464, 48, 320, [("weapon", "atk", "Flat", "+19", "added"), ("weapon", "str", "Flat", "+2", "added"),
                                         ("war-cry", "atk", "Percent", "+25", None)])
    b.append(before)
    b.append(after)
    b.append(arrow(350, 104, 450, 104))
    b.append(text(176, 48 + hb + 26, "Get(atk)", 11.5, MUTED, None, "middle"))
    b.append(text(176, 48 + hb + 54, "50", 24, TEXT, 700, "middle"))
    b.append(text(624, 48 + ha + 26, "Get(atk)", 11.5, MUTED, None, "middle"))
    b.append(text(624, 48 + ha + 54, "60", 24, GREEN, 700, "middle"))
    save("diagram-sources", 800, 48 + ha + 72, "\n".join(b))


# ---------------------------------------------------------------- preview
def preview():
    b = []
    b.append(formula(155, 34, [("5 + 20 + 15 → 40", None)], 11))
    b.append(node(20, 46, 270, "hero", "live collection", TEXT,
                  [("weapon", "atk +15", None), ("Strength", "10", RED)], ("Attack", "40", GREEN)))
    b.append(text(400, 96, "CreatePreview(axe,", 12, TEXT, 700, "middle"))
    b.append(text(400, 113, 'removeSource: "weapon")', 12, TEXT, 700, "middle"))
    b.append(arrow(304, 128, 496, 128))
    b.append(text(400, 150, "hero stays untouched", 11.5, MUTED, None, "middle"))
    b.append(formula(645, 34, [("5 + 24 + 19 → 48", None)], 11))
    b.append(node(510, 46, 270, "preview", "independent copy", PURPLE,
                  [("weapon", "atk +19, str +2", None), ("Strength", "12", RED)], ("Attack", "48", GREEN),
                  dashed=True, badge=("Temp", PURPLE)))
    b.append(text(712, 129.5, "+2", 11.5, MUTED, 700, "end"))
    b.append(text(712, 161, "+8", 11.5, MUTED, 700, "end"))
    save("diagram-preview", 800, 196, "\n".join(b))


overview()
stat_graph_window()
lifecycle()
scaling()
pipeline()
diminishing()
sources()
preview()
print("done")
