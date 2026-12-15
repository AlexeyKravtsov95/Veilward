"""Мастера ENEMY.REWORK.1. Координаты в квадратах 200×200, Y направлена вниз."""
import argparse
from io import BytesIO
from pathlib import Path

import cairosvg
from PIL import Image

INK = '#20172d'
PAPER = '#fff2ce'
GOLD = '#ffc362'
LIGHT = '#fff4a8'
RED = '#e5332a'
LACQUER = '#8f1b34'
VIOLET = '#493151'
NAVY = '#30253e'
PEACH = '#da9c86'
JADE = '#4b998e'


def path(color, contour, width=0, stroke=INK):
    return (f'<path fill="{color}" stroke="{stroke if width else "none"}" '
            f'stroke-width="{width}" d="M{contour}Z"/>')


def group(transform, *parts):
    return f'<g transform="{transform}">{"".join(parts)}</g>'


def knot(x, y, scale=1):
    return group(f'translate({x} {y}) scale({scale})',
        path(RED, '0 -4C-17 -22 -21 13 -4 5L0 11L5 5C22 14 17 -21 0 -4', 3),
        path(INK, '-3 0Q-11 -7 -10 2L-5 2L0 0Q12 -7 10 2L6 2'),
        path(GOLD, '-4 0L0 -5L4 0L0 5'))


def raster(parts, width, height):
    # Равномерный масштаб в пределах исходного холста, одинаковый для всей тройки.
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{width*3}" height="{height*3}" '
           f'viewBox="0 0 200 200" stroke-linejoin="round" stroke-linecap="round">{parts}</svg>')
    with Image.open(BytesIO(cairosvg.svg2png(bytestring=svg.encode()))) as master:
        return master.convert('RGBA').resize((width, height), Image.Resampling.LANCZOS)


def sandal(x, y, angle):
    return group(f'translate({x} {y}) rotate({angle})',
        path(NAVY, '-11 -18L7 -18L8 -10Q23 -11 23 -1L-10 0Z', 4),
        path(GOLD, '-9 -16L7 -17L8 -12L-9 -10'),
        path('#c07949', '-10 -4Q17 -8 22 -5L21 -2L-10 -1'),
        path(PAPER, '6 -6L13 -10L18 -8L14 -6'))


def shade(i):
    # Середина, опора на ближнюю ногу, опора на дальнюю. Две траектории локтей.
    planted = path(VIOLET, '88 131L118 132L118 151L106 177L88 177L91 151L80 146', 5) + sandal(98, 188, 0)
    reach = path('#69405c', '89 129L120 128L145 141L159 165L143 176L125 153L94 156', 5) + sandal(153, 177, -33)
    kick = path(NAVY, '80 126L114 139L83 165L47 157L42 138L73 143', 5) + sandal(36, 152, -61)
    folded = path(NAVY, '104 129L130 133L122 153L76 163L71 146L99 143', 4) + sandal(66, 156, -70)
    # Широкая подошва одной ноги остаётся на уровне дороги, вторая уходит в воздух.
    near_kick = (path('#69405c', '88 125L112 137L73 168L52 167L49 147L68 147', 5)
                 + sandal(43, 163, -68))
    far_reach = path(NAVY, '102 132L144 131L151 174L132 173L123 154L100 154', 5) + sandal(143, 183, -12)
    legs = (folded + planted, kick + reach, far_reach + near_kick)[i]
    forward = (path(VIOLET, '127 96L144 110L166 90L179 100L150 136L119 128', 5)
               + path('#855875', '137 111L145 118L164 98L149 128')
               + path(GOLD, '158 99L170 107L166 113L154 106')
               + path(VIOLET, '160 94Q158 77 170 84Q174 75 179 82L185 91L180 101L171 104', 4))
    rear = (path(NAVY, '112 91L85 93L52 114L60 148L91 139L86 123L116 119', 5)
            + path('#815677', '61 113L93 99L75 117L81 132L63 136')
            + path(GOLD, '54 115L60 110L71 137L65 140')
            + path(VIOLET, '59 117L46 118L39 130L48 141L64 135', 4))
    sleeve = (path(VIOLET, '104 98L90 126L121 145L149 127L141 112L121 119L122 100', 5)
              + path(GOLD, '128 117L134 114L144 130L137 134')
              + path('#7b536d', '99 112L105 126L123 123L116 134L95 126')
              + path(VIOLET, '138 113L148 102L160 106L164 119L152 130L144 127', 4))
    coat = (path(NAVY, '88 86L146 94L129 122L144 144L121 139L95 159L83 143L47 150L27 135L63 122', 5)
            + path('#774775', '98 94L125 106L91 126L48 138L72 119')
            + path('#ac7390', '89 108L64 130L103 113')
            + path('#f6cb90', '32 135Q63 147 104 119L79 142L49 147')
            + path(PAPER, '99 149L119 124L135 137L117 134')
            + path(INK, '99 115L132 112L130 124L94 129')
            + path(GOLD, '120 115L129 116L125 122L116 122'))
    scarf = (
        '107 96Q79 60 41 78L21 72L36 91L14 105Q63 88 83 105L103 111',
        '107 93Q87 72 64 68L29 54L39 74L16 82Q47 94 63 87L102 112',
        '109 97Q82 100 59 83L31 94L9 92L20 105L13 116Q46 118 63 104L99 113')[i]
    ribbon = group(f'rotate({(0, 15, -12)[i]} 103 93)',
        path(LACQUER, '105 91Q78 69 65 64Q46 55 33 49L52 45L61 32Q67 62 105 82', 3),
        path('#ff6740', '50 48L59 41L67 58'))
    mask = (
        path(NAVY, '95 98L65 82L78 78L55 52L77 54Q64 25 108 26L139 36L159 67L139 101', 5)
        + path('#604469', '62 56L94 63L75 65L99 81L83 78')
        + path(PAPER, '95 62L84 26L122 36L133 12L152 41Q178 54 175 78L165 92Q152 107 121 96L99 88L78 90L89 74L74 60', 5)
        + path(PEACH, '92 33L105 60L85 64L102 71L90 84L114 80L143 97L119 94L99 85L84 88L95 74L79 62L98 64')
        + path(PEACH, '126 37L133 21L145 40L135 33')
        + path('#fffbe5', '106 44Q144 32 166 57L142 49L112 55')
        + path(RED, '104 37L133 46L150 61L134 57L124 48L116 47L122 54L112 51')
        + path(RED, '107 71L119 74L135 87L117 81L126 89L109 82')
        + path(INK, '108 62Q127 58 154 76Q123 89 108 62M157 74Q157 61 167 57L169 69L162 78')
        + path('#ff910f', '120 66L145 76Q127 80 120 66M161 72L166 63L166 70')
        + path(LIGHT, '126 67L132 69L134 75L129 73')
        + path(INK, '146 83L163 82L158 89L156 86L149 92L137 88L148 89L153 86'))
    return legs + group(f'translate(0 {(0, 4, 3)[i]})',
        (forward, forward, rear)[i], coat, (sleeve, rear, sleeve)[i], ribbon,
        path(RED, scarf, 4), path('#ff8c43', ('32 87Q57 69 82 92Q57 80 32 87',
             '41 71L78 81L53 79','26 101L55 92L39 103')[i]),
        group(f'rotate({(0, -4, 4)[i]} 124 90)', mask),
        path(LACQUER, '88 86Q112 97 142 95L131 109L105 103', 3),
        path('#ff4732', '94 90L123 97L131 102L104 98'), knot(127, 104, .78))


def swarm(i):
    # Узкий корпус для очереди с интервалом семь тиков, короткий отстающий кончик уха.
    feet = (
        '78 136L101 141L91 184Q67 191 70 151M107 142L133 133L149 166L126 166',
        '64 129L89 150L53 178Q45 173 64 129M108 143L135 135L145 182Q123 192 108 143',
        '68 137L94 146L98 183Q69 194 68 137M105 150L124 137Q167 157 160 171L127 174')[i]
    ears = (
        '71 89L29 36L55 22L89 38L102 74M115 69L129 13L147 43L144 83',
        '74 94L52 51L14 53L40 25L75 32L101 70M115 66L113 18L143 43L146 82',
        '62 92L44 65L21 77L35 39L70 45L100 77M113 69L134 24L151 52L141 79')[i]
    return path(VIOLET, feet, 6) + group(f'translate(0 {(0, 5, 1)[i]})',
        path('#5c3167', ears, 6),
        path('#c65373', ('33 37L55 26L78 39L56 45M130 22L142 46L126 39',
             '23 47L42 30L67 36L52 43M118 26L138 45L124 42',
             '28 66L38 44L65 49L43 58M135 32L145 51L129 49')[i]),
        path('#653674', '47 97Q66 45 121 55Q172 60 175 108Q179 150 132 162Q96 173 64 155Q33 135 47 97', 7),
        path('#a760aa', '49 104Q65 54 117 59L86 84L63 106'),
        path('#382441', '47 116Q67 151 121 143L165 128Q149 160 110 162Q60 165 47 116'),
        path('#df796f', '65 141L86 146L78 151'),
        group(f'rotate({(0, -8, 8)[i]} 121 102)',
            path(PAPER, '84 99Q90 62 127 62Q166 65 174 106L166 141L148 122L128 129L118 124L93 133L80 116', 5),
            path(PEACH, '87 102L102 118L118 122L94 127L85 117'),
            path(RED, '119 72L136 76L144 91L129 87'),
            path(INK, '91 91Q118 90 137 112Q106 127 91 91M145 110Q146 96 162 89Q170 112 145 116'),
            path('#ff9c12', '101 96Q116 98 128 110Q109 114 101 96M151 109L161 96Q163 110 151 109')),
        group(f'rotate({(0, 16, -12)[i]} 63 126)',
            path(RED, '60 118L32 98L11 117L28 114L54 134L23 155L47 151L69 127', 4)),
        knot(65, 123, 1.15),
        group(f'rotate({(0, -30, 25)[i]} 92 144)',
            path('#884b91', '81 140Q90 130 106 140L101 158L89 150', 4)))


def armored(i):
    # Нога на земле прямее согнутой, дальняя темнее. Плечи идут навстречу шагу.
    boot = (path('#264858', '-17 -42L17 -42L16 -14Q32 -11 29 1L-14 1L-19 -14', 5)
            + path(JADE, '-14 -33L14 -36L12 -14L-9 -10')
            + path(GOLD, '-13 -30L15 -32L12 -27L-13 -24M0 -7L17 -12L25 -6L11 -6')
            + path(INK, '-15 -5H27V0H-14'))
    legs = (
        group('translate(126 175) rotate(-12)', boot) + group('translate(76 185)', boot),
        group('translate(57 179) rotate(10)', boot) + group('translate(136 181) rotate(-22)', boot),
        group('translate(106 185)', boot) + group('translate(74 169) rotate(-23)', boot))[i]
    shoulder = (
        path('#244355', '9 102Q12 48 56 41Q79 43 92 70L78 111L52 101L28 114L33 96', 5)
        + path(JADE, '12 95Q25 37 62 47L77 54L50 81L32 83')
        + path('#8ad6b6', '25 70Q44 40 68 51L51 53L41 69L37 60')
        + path('#356773', '35 103L48 74L81 59L89 70L74 96L51 90')
        + path(GOLD, '12 88Q46 64 84 85L81 91Q45 73 12 95M51 53L57 49L45 74L39 75')
        + path('#ffdfa0', '55 64L61 59L66 66L60 71')
        + path(INK, '14 98Q45 82 80 98L78 105L49 96L33 109L36 94'))
    fist = (
        path(VIOLET, '32 95L66 88L76 122L68 137L48 143L31 129', 5)
        + path('#81506a', '38 118L48 113L53 125L59 117L68 134L56 137')
        + path('#336067', '27 114L31 94L71 88L73 108L56 107L37 117', 4)
        + path(GOLD, '33 105L52 96L56 101L33 112'))
    cuirass = (
        path('#20354a', '64 64L135 49L166 107L146 115L165 151L116 153L94 165L29 149L64 112', 5)
        + path(JADE, '77 77L125 97L151 84L149 112L124 120L73 102')
        + path(GOLD, '76 94L124 111L149 100L147 105L124 117L75 99')
        + path(INK, '71 85L123 105L150 90L123 99')
        + path('#457e76', '75 112L109 125L90 156L46 144M127 125L139 118L156 146L122 146')
        + path('#74b6a1', '76 116L91 121L71 146L50 141M132 127L140 137L128 144')
        + path(GOLD, '48 139L91 149L88 156L43 145M120 144L154 140L159 146L119 150M81 124L87 134L78 138L73 130')
        + path(LACQUER, '112 125L124 123L113 155L109 144L99 149', 3) + knot(116, 121))
    helm = (
        path(INK, '72 65L87 32L114 25L147 31L167 59L148 85L123 93L92 81', 4)
        + path('#306061', '70 66Q85 17 123 26Q147 24 168 58Q137 50 95 71L79 81', 4)
        + path('#599c89', '89 51L102 32L127 28L113 53L95 62')
        + path('#93cfb0', '101 36L119 30L109 44L95 46')
        + path('#1e394a', '77 66L99 45L95 60L121 51L134 35L141 52L157 53L123 58L93 73')
        + path(GOLD, '87 70Q129 42 167 57L140 56L109 65L92 74')
        + path('#ff920d', '103 69L133 73L155 63L145 76L132 75L121 80')
        + path(LIGHT, '113 71L129 74L121 76M137 73L151 66L144 73')
        + path('#d47d37', '129 49Q100 43 90 21L106 23Q112 36 129 38L137 14L147 23', 3)
        + path('#ffe195', '96 24L105 25L119 39L108 35M131 42L138 18L142 24')
        + path(GOLD, '120 93L127 86L134 92L128 100'))
    return legs + group(f'translate({(0, -4, 4)[i]} {(0, 3, 5)[i]})',
        group(f'translate({(188, 195, 182)[i]} 15) scale(-.69 .84)', fist, shoulder),
        cuirass, helm,
        group(f'translate({(0, 13, -3)[i]} {(0, -5, 5)[i]}) rotate({(-6, -13, 4)[i]} 58 76)', fist),
        group(f'rotate({(0, -9, 7)[i]} 77 63)', shoulder))


def flyer(i):
    # Перегиб меняет сторону. На нижнем взмахе видна тёмная изнанка бумаги.
    near = (
        ('93 104L55 52L7 55L29 102L61 101L78 119', '10 58L55 55L85 97L46 80L31 99',
         '13 60L51 69L78 96L46 80L32 91', '31 100L46 82L78 99L65 100'),
        ('94 111L73 41L12 9L34 82L56 83L77 116', '16 14L70 43L89 102L53 64L36 79',
         '20 19L65 51L83 93L53 64L37 76', '37 81L53 65L82 97L60 84'),
        ('96 89L40 104L10 171L65 150L74 125L93 115', '91 94L43 106L15 165L54 127L77 118',
         '28 143L45 109L84 96L52 119L46 133', '19 163L55 128L73 120L62 147'))[i]
    far = (
        ('99 92L142 41L190 47L165 88L136 94L118 115', '110 89L144 44L185 49L149 64L129 88'),
        ('100 100L127 44L180 10L160 79L129 109', '106 97L130 45L176 15L147 63L151 77'),
        ('102 88L161 83L188 144L147 128L133 108L117 115', '110 91L157 86L183 140L149 107L136 108'))[i]
    tails = ('86 106Q53 107 34 134L13 144Q20 122 46 118L16 116Q40 99 86 106',
             '85 106L50 124L29 156L15 159L42 127L19 128L36 116',
             '91 106L55 101L32 83L14 86L35 95L17 102L46 113')[i]
    return (path(RED, tails, 4)
            + path('#228497', far[0], 5) + path(PAPER, far[1])
            + path('#205376', '64 119L81 86L122 83L117 112L84 125L50 141', 4)
            + path('#6be3d3', '64 127L91 99L116 109L88 117')
            + path('#235476', near[0], 5) + path('#55dbd1', near[1])
            + path(PAPER, near[2]) + path('#3291a0', near[3])
            + path('#2d8d9d', '86 103L107 82L113 48L140 79L123 105L97 118', 4)
            + path('#96f6dd', '90 105L104 91L119 104L99 114')
            + path('#163451', '113 54L124 76L112 87')
            + path(PAPER, '107 72L141 64L151 86L141 102L122 111L108 91', 4)
            + path(RED, '120 72L134 69L141 78L133 80')
            + path(INK, '113 82L138 91L125 98L118 94')
            + path(GOLD, '121 88L132 92L125 94')
            + path(GOLD, '137 92L149 88L169 102L138 98', 3)
            + knot(78, 114, .77))


def warden(i):
    # Грива, полы и маятник поворачиваются вокруг разных точек.
    mane = (
        path('#f0c7ae', '137 70Q102 101 56 104L69 89L40 94L61 70L47 69L83 52L69 47L95 39L78 25L111 30L101 13Q142 24 143 53', 3)
        + path(PAPER, '111 20L131 35L107 32L92 28L103 39L81 46L111 42L89 57L58 65L74 67L51 84L83 73L68 93L113 72L119 55')
        + path('#b47177', '69 81L111 49L96 71L124 55L106 73L78 90L94 73')
        + path('#fffce7', '87 62Q97 44 112 43L105 50L124 41L105 61L102 52'))
    robe = (
        path(NAVY, '102 60L145 67L158 108L183 155L156 150L166 167L138 162L108 182L85 173L51 179L67 161L37 166L74 117L72 77', 4)
        + path('#643a66', '97 99L120 105L107 169L90 159L74 172L81 151L54 157L88 122M141 109L174 151L150 145L159 162L131 151')
        + path('#a16484', '106 128L92 156L104 164M143 124L150 143L169 149')
        + path('#377178', '101 111L116 119Q89 152 51 157L74 135', 3)
        + path(GOLD, '60 147L98 130L111 121Q89 149 53 155M149 151L155 160L138 155')
        + path(PAPER, '116 71L129 86L150 70L127 100L92 76L120 85')
        + path(LACQUER, '123 96L144 72L138 91L164 104L129 100L144 150L130 145L122 119L111 139L114 110L77 121L94 95', 3)
        + path('#ff4731', '123 110L132 126L141 146L132 142M93 107L110 103L82 116')
        + path('#b57537', '82 88L151 92L151 101L80 96', 2)
        + knot(124, 96, .88) + knot(123, 108, .66))
    guard = (
        path(VIOLET, '149 80L177 83L183 119L173 145L144 120', 4)
        + path(PAPER, '150 103L178 123L172 136L171 126L154 118')
        + path(RED, '167 93L178 111L180 137L171 118')
        + path('#cf7632', '133 78Q142 60 162 55L160 47L171 50L174 58Q188 68 189 104L165 93L145 96L151 82', 4)
        + path('#fff0ad', '139 74L161 60L169 58L164 51L172 54L171 62L184 82L166 71L151 74')
        + path('#763b36', '146 76Q158 67 178 79L179 86L163 79')
        + path(GOLD, '149 93L166 86L186 98L167 91'))
    face = (
        path(RED, '125 47Q108 32 112 6Q119 25 139 33L143 11Q156 33 151 49', 3)
        + path('#ff9050', '115 18L125 34L135 37L120 34M145 21L150 37L145 32')
        + path(PAPER, '112 31L135 38L148 34L154 50L151 76L124 65L113 54L102 45L115 45', 3)
        + path(PEACH, '118 49L129 60L148 72L125 63L111 48')
        + path(RED, '116 35L134 41L143 53L131 46L123 45M146 39L149 48L145 51M119 50L132 58L134 64L126 60')
        + path(INK, '124 46L137 50L145 63L131 56M146 59L151 49L150 59L148 63M144 69L151 68L150 74')
        + path('#ff9f15', '130 49L136 52L140 57L134 54M148 58L150 54L149 59'))
    sleeve = (
        path(VIOLET, '110 76L91 61L55 52L46 71L53 125L101 104', 4)
        + path(PAPER, '65 60L80 65L86 84L95 80L85 95L53 114L60 98L73 85')
        + path('#a65e7e', '61 105L85 87L96 82L91 95')
        + path(GOLD, '51 67L56 61L60 107L54 115'))
    # Точка подвеса в руке остаётся единой для рукояти, юбки колокола и кисти.
    bell = (
        path('#b16a32', '6 -7C-2 -31 -37 -19 -26 0L-19 6L-19 21L-9 20L-9 3L-2 0L-4 -5L-14 -1C-29 -2 -17 -19 -8 -11L-3 -3', 3)
        + path(GOLD, '-24 -9L-19 -15L-11 -15L-19 -11L-21 -5M-17 4L-13 3L-13 17L-17 16')
        + path('#c77a34', '-21 15L-7 15L-5 24Q4 28 5 43L12 59Q-11 73 -39 61L-33 41Q-32 28 -23 24', 3)
        + path('#ffca69', '-19 18L-12 17L-13 24L-7 26Q3 36 2 47L8 57L-32 56L-24 34L-15 28')
        + path('#72313a', '-31 39Q-18 25 2 36Q-12 31 -31 39M-35 52Q-16 42 5 50L6 53Q-12 46 -35 55')
        + path('#fff4ab', '-25 43L-19 30L-11 28L-17 45M-30 52L-16 48L-21 56')
        + path(INK, '-38 60Q-17 49 10 58Q-4 74 -38 60', 2)
        + path(RED, '-17 62L-12 62L-11 73L-1 90L-16 87L-28 92L-20 74', 3)
        + path('#ff8953', '-15 74L-12 84L-19 89')
        + path(GOLD, '-20 60Q-14 55 -9 60L-10 67L-19 68', 2))
    legs = (
        group('translate(78 181)', sandal(0, 0, 8)) + sandal(132, 189, 0),
        sandal(63, 186, 4) + sandal(157, 182, -23),
        sandal(121, 186, -8) + sandal(66, 185, -9))[i]
    return legs + group(f'translate({(0, -2, 2)[i]} {(0, 3, 1)[i]})',
        robe, group(f'rotate({(0, 4, -5)[i]} 105 63)', sleeve),
        guard, group(f'rotate({(0, 6, -6)[i]} 126 53)', mane),
        group(f'rotate({(0, -2, 2)[i]} 133 51)', face),
        group(f'translate({(55, 60, 53)[i]} {(59, 56, 61)[i]})',
              group(f'rotate({(0, 10, -12)[i]})', bell),
              path('#704568', '-6 -8L4 -11L11 -5L9 6L2 10L-6 4', 3),
              path('#bd8293', '-4 -5L2 -8L6 -6L1 -4L-3 1')))


def draw(name, frame):
    design, width, height = MASTERS[name]
    return raster(design(frame), width, height)


def export_family(name):
    """Отдельный экспорт в указанный каталог без перезаписи остальных спрайтов."""
    from prepare_sprites import encode_png
    parser = argparse.ArgumentParser(description=f"Экспорт трёх поз {name}")
    parser.add_argument("output_dir", type=Path)
    output = parser.parse_args().output_dir
    output.mkdir(parents=True, exist_ok=True)
    for index in range(3):
        key = f"{name}Stride{index}"
        (output / (key + ".png")).write_bytes(encode_png(key, draw(name, index)))


MASTERS = {
    'ArmoredShade': (armored, 368, 350),
    'Flyer': (flyer, 192, 192),
    'Warden': (warden, 359, 384),
    'Shade': (shade, 361, 384),
    'Swarm': (swarm, 192, 192),
}
