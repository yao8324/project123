# The Sixth Chime · English VR demonstration

[Videos](video) · [Screenshots](images) · [Figure captions](Captions.md) · [Offline gallery](index.html)

These clips show simulated head movement, joystick input and controller rays in the Unity Editor. Each clip starts at a separate test location. No PICO Space Pro headset was used for capture. For a report, credit the footage as **The Sixth Chime — VR interaction simulated in the Unity Editor**.

| Scene | Duration | Screenshots |
| --- | ---: | --- |
| [01 Arriving at the library](video/01-entry.mp4) | 12.50 s | [01 The Glorious Library](images/01-entry.png) · [02 Aiming at the terminal](images/02-entry.png) · [03 Choosing a visit](images/03-entry.png) |
| [02 Finding Paper Bridge](video/02-search.mp4) | 15.30 s | [04 Opening the catalogue](images/04-search.png) · [05 Typing with a controller](images/05-search.png) · [06 Finding a match](images/06-search.png) |
| [03 Taking a book off the shelf](video/03-shelf.mp4) | 14.20 s | [07 The display gallery](images/07-shelf.png) · [08 Selecting Paper Bridge](images/08-shelf.png) · [09 Picking up the book](images/09-shelf.png) · [10 Reading with both hands](images/10-shelf.png) |
| [04 Filing the field record](video/04-file.mp4) | 8.50 s | [11 Finding the correct shelf](images/11-file.png) · [12 Placing the record](images/12-file.png) · [13 Receiving the ward](images/13-file.png) |
| [05 Activating the Core Register](video/05-relay.mp4) | 10.80 s | [14 Approaching the repair team](images/14-relay.png) · [15 Targeting the crystal](images/15-relay.png) · [16 Continuing the story](images/16-relay.png) |

The five silent MP4 files run for a combined 61.3 seconds at 30 fps. The videos and all 16 PNG screenshots are 1920 × 1080. The English catalogue, book pages, prompts and story dialogue were captured directly in the game.

## Viewing and sharing

On GitHub, open a video or image and choose **Download raw file**. To view everything offline, keep the folder intact and open `index.html` in a browser. Each screenshot opens at full resolution.

To export only the English material from a checkout, run this command at the repository root.

```sh
git archive --format=zip --output=TheSixthChime-VR-EN.zip --prefix=VR-Report-EN/ HEAD:Docs/TheSixthChime/VR-Report-EN
```

## Reproducing the search demonstration

1. Select English and open the tracked preview of the Glorious Library with the sample collection.
2. Open Search library and select Keyboard. Check the right-trigger instructions. An English-only collection should show Cancel and Search across the bottom row.
3. Use the right trigger to enter **PAPER BRIDGE**, including the space, and choose Search.
4. Select the result and follow IRIS to **G01 · T01**. Open **04 Paper Bridge** and compare the page with the matching passage in the catalogue.

The keyboard instructions are in `Assets/Scripts/UI/MemoryLibraryScreen.Documents.cs`. The layout is in `Assets/Scripts/UI/TrackedCataloguePanel.cs`. Collections containing Chinese characters retain their character picker.
