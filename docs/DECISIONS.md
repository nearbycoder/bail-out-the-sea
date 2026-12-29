# Decisions

- **The moon holds the plug's chain.** GAMES.md asks for a plug with a chain at the very bottom and for the moon to bring the tide back. We joined the two: the chain goes up to the moon, tides are her pulling, and the ending is helping her. It gives the first picture of the game a mystery and the prestige a reason.
- **The workspace floats.** Boat, mouths, machines and shop sink with the water and the city rises around them, so the progress bar is the view itself. Fourteen fixed stations keep every picture composed; walking is free at every drained station.
- **Throws are aimed at a place, not at a direction.** You drag to where it should land; a flick adds distance and pay. It works the same with a mouse, a thumb, a stick and a keyboard, and holding repeats the last throw for ever, so nobody has to click fast.
- **High tide never takes away anything with a name.** Only level, coin, machine levels and bucket size go back.
- **One shader and one vertex format for everything solid**, colours in the vertices, 20 tileable materials baked in bloodshot. Small download, few draw calls, one look.
- **Any orientation.** The work camera has a portrait and a landscape framing.
- **Web build in DXT for computers and ASTC for phones**, from the shared kit's packer.
- **Released late rather than broken.** The plan was 11:50 on 29 December. The browser build still drew every model as a dark shape then (a shader line WebGL refuses), so we went on past it.
- **Moving on goes under water, through a short dip to dark.** The camera used to fly through the houses.
- **Coarser versions of far models are made while the game loads**, not shipped: no download, and a third fewer triangles on browsers and phones. The near version is always the full one.
- **Leaner sound in the browser and on phones**, full quality on computers.
- **The trench may be dark, but never black.** The smokers were unreadable; the vents now light their walls. At the plug a light beside the moon had burnt her and the water white; it is a fifth of what it was.
- **Low and Medium draw the world once, not twice.** Corner shade used to need a second pass over everything; there it now comes from the depth that is there anyway. The reflection, drawn every second frame, uses the coarsest models. The most expensive frame is now cheaper than the cheapest one was.
- **1.0.1 went out at 15:36 on 29 December**, all four downloads and the browser game together. The builds before it died with the program that had started them, so long builds now run as services of the user.
- **Phones get their own textures in the browser.** The first full build silently kept the computer's kind, which a phone unpacks to four bytes a pixel. The material sheets are ASTC 5x5, the rest 6x6.
