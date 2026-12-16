"""Отдельный экспорт ArmoredShade по мастер-контурам ENEMY.REWORK.1."""

from procession import draw, export_family


def draw_frame(frame):
    return draw("ArmoredShade", frame)


if __name__ == "__main__":
    export_family("ArmoredShade")
