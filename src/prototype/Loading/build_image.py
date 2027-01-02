"""Joins what the loading screen shows in one image: a white corner, the head of the logo, and the name."""

from pathlib import Path

from PIL import Image

WIDTH = 768
CORNER = 8
GAP = 4
NAME_LEFT = 470  # Where the name starts in the logo, after the head.


def trim(image):
    return image.crop(image.getbbox())


def main():
    here = Path(__file__).resolve().parent
    brand = here.parents[2] / "docs" / "brand"
    head = trim(Image.open(brand / "mark.png").convert("RGBA"))
    logo = Image.open(brand / "logo-dark.png").convert("RGBA")
    name = trim(logo.crop((NAME_LEFT, 0, logo.width, logo.height)))
    head = head.resize((WIDTH, round(head.height * WIDTH / head.width)), Image.Resampling.LANCZOS)
    name = name.resize((WIDTH, round(name.height * WIDTH / name.width)), Image.Resampling.LANCZOS)

    top = CORNER + GAP
    bottom = top + head.height + GAP
    image = Image.new("RGBA", (WIDTH, bottom + name.height))
    image.paste((255, 255, 255, 255), (0, 0, CORNER, CORNER))
    image.paste(head, (0, top))
    image.paste(name, (0, bottom))
    image.save(here / "loading.png", optimize=True)
    print(f"Image: {image.size}. Head: {top}, {head.height}. Name: {bottom}, {name.height}.")


main()
