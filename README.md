# Lost Drive

You threw away the hard drive that holds the key to 8,000 BTC. Then you spent your last dollar buying the landfill. Now you have a shovel, an empty backpack and a lot of ground to cover.

**[Play in your browser](https://lost-drive.warnify.org/)** · [Game overview in Russian](https://lost-drive.warnify.org/onepager.html) · [PDF](public/onepager.pdf)

[![Three robotic arms feed scrap onto a branching conveyor network that leads to the recycling depot](public/yard.png)](https://lost-drive.warnify.org/)

Lost Drive is a 3D digging and automation game built with Unity. Play on desktop or mobile in [English](https://lost-drive.warnify.org/?lang=en), [Русский](https://lost-drive.warnify.org/?lang=ru), [简体中文](https://lost-drive.warnify.org/?lang=zh) or [हिन्दी](https://lost-drive.warnify.org/?lang=hi).

The game saves your progress automatically in your browser. The live site and a local preview keep separate saves.

## Your first shift

1. Walk over the cans to the right of the trailer. Take them to the green depot and press **E** to sell your first load.
2. Spend the proceeds on better tools and a cart. Build conveyors and put robotic arms at their inlets to keep scrap moving while you dig.
3. Use the metal detector to locate buried drives. Check each one on the computer by the trailer to see what you found.

## Controls

| Action | Desktop |
| --- | --- |
| Move and sprint | WASD or arrow keys. Hold Shift to sprint |
| Use the selected tool | Hold left click to work at the cursor or Space to work straight ahead |
| Rotate the camera and zoom | Drag with the right mouse button and scroll the wheel |
| Interact or carry an item | E to interact, F to pick up or drop |
| Switch tools | 1–7 |
| Open backpack, map or upgrades | Tab, M or U |
| Manage robots or conveyors | B or C |

On a touchscreen, push the joystick to its edge to run. Hold the tool button to work, drag the ground to rotate the camera and pinch to zoom.

### Connecting conveyors

Once you own a conveyor, press **C** to edit it. Select a section and tap **Connect** to repair its joint. To redirect it, click **To section #** and pick a numbered inlet in the yard or select the receiving section on the map.

Use **Q** and **R** to rotate in 45° steps, or drag the ring for a finer angle. **F** toggles snapping. Press **Enter** to confirm the preview or **Esc** to discard it. Cargo waits at a gap and resumes moving when the connection is restored.

## Run locally

The repository includes a [ready-to-play WebGL build](Unity/Build/Web/Build). You can run it without installing Unity.

**On macOS**, install Python 3 and double-click [Play.command](Play.command) in Finder. The launcher starts a local server and opens the game in your browser.

**From a terminal**, use Git, Python 3 and npm.

```sh
git clone https://github.com/Rus-Lan-R/lost-drive.git
cd lost-drive
npm run preview
```

Open [127.0.0.1:4182](http://127.0.0.1:4182/) and keep the terminal open while playing. Press Ctrl+C to stop the server.

## Development

The build and simulation scripts target macOS. Use Node.js 24 as specified in [.nvmrc](.nvmrc) and Unity [6000.3.31f1](Unity/ProjectSettings/ProjectVersion.txt) with Web Build Support. Open the [Unity project](Unity) and load [Yard.unity](Unity/Assets/Scenes/Yard.unity) to work in the editor.

```sh
npm ci
npm test
npm run build
```

- `npm test` checks generated assets and runs the [C# simulation tests](Unity/Assets/Editor/SimulationTests.cs).
- `npm run assets` regenerates assets and the game catalog after changes in [src](src).
- `npm run build` runs the simulation in Unity, rebuilds the player and updates [the build manifest](deploy/web-build.json). Run it after changing Unity sources, then commit the updated build and manifest together.

For browser tests, install Chromium once with `npx playwright-core install chromium`. Start `npm run preview`, then run `npm run test:web` or `npm run test:locales` in a second terminal.
