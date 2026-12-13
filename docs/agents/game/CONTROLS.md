# Controls

Every key in Kehai. The same list is in the game: **Controls** in the main menu, or **Esc**, then **Keys**.

Keys marked *(in the replay)*, *(on the F1 map)* or *(in the blink test)* only work while that panel is open.

## Main menu

| Key | What it does |
|---|---|
| Up / Down, mouse | Choose |
| Enter / click | Select |
| Esc (main menu) | Back, from a question or a settings page |

## Moving

| Key | What it does |
|---|---|
| W A S D | Walk |
| Mouse | Look around |
| Left Shift (hold) | Sprint; stands you up if you're crouching. Loud: Karen hears it |
| Left Ctrl (hold) | Crouch while held; let go to stand up. Quiet, and slow |
| Space | Jump |

## Hands and work

| Key | What it does |
|---|---|
| E | Use what you're looking at: pick up, stock a shelf, open or close a door (also while it's swinging), serve, talk, switch the radio, switch the PA off or on (the PA box in the staff room), announce at closing time that the store is closed (the PA microphone beside it), talk to Kenji, pick up a box blocking a door |
| E (hold) | Mop a spill (with the mop in hand), clear a crate wall, unplug a camera, scrub footprints, restart a stopped time clock (3 s). In the backstreet, 20 s each: reset the breakers (the breaker box), reset the fridges (the fridge control box), fix the store's cameras (the camera box) |
| E (nothing in view) | Use what's in your hand, such as switching the torch on or off |
| Q | Put down what you're holding |
| Q (hold, then let go) | Throw it; hold longer to throw harder |
| 1 2 3 4 / mouse wheel | Choose a hand slot |
| C | Show or hide the task list |

## Customers

| Key | What it does |
|---|---|
| Up / Down | Choose an answer when a customer asks you something |
| E / Enter | Give that answer |

## Menus and maps

| Key | What it does |
|---|---|
| Esc | Pause: settings (sound, display, mouse, webcam), every key, Karen's tricks with a video of each, restart the shift or the main menu; closes any open panel |
| F1 | Live map of the store and what Karen is doing, in plain words. The mouse stays the game's: no cursor, and you can keep walking |
| H (on the F1 map) | Karen's guess of where you are, as a heat map |
| R (on the F1 map) | Her guesses of the route you're taking |
| T (on the F1 map) | Technical view: goal scores and her thought log |
| F2 | Replay the shift so far |
| Space (in the replay) | Play or pause |
| 1 / 2 / 3 (in the replay) | Speed: 1x, 4x, 16x |
| Left / Right (in the replay) | Jump back or forward 5 seconds |
| O (in the replay) | Open the full shift report in your browser |

## Blinking (webcam)

| Key | What it does |
|---|---|
| F8 | Open or close the webcam panel. Turn tracking on or off, calibrate, and test your blinks |
| Y / N | Answer the webcam question |
| R (in the blink test) | Restart the camera helper |
| V (in the blink test) | Switch to the next camera |
| M (in the blink test) | Switch between the Apple Vision and MediaPipe helpers |
| B (hold) | Close your eyes with the keyboard; tap it to blink |

## After a shift

| Key | What it does |
|---|---|
| Enter | Continue |
| O | Open the shift report in your browser |
| R | Watch the shift again in 3D |
| Q | Hand in your notice (from shift 5) |
| Enter (after a career ends) | Back to the main menu |

## 3D replay

The shift as it happened, in the store: any camera, her mind drawn in, the clip moments on the
timeline. Open it with **R** after a shift, or in the editor with Kehai → Replay.

| Key | What it does |
|---|---|
| Space | Play or pause |
| Left / Right | Back or forward 5 seconds |
| , / . | Back or forward one frame (pauses) |
| - / = | Slower or faster, from 0.1x to 4x |
| [ / ] | The previous or next clip moment |
| Home / End | The start or the end of the shift |
| 1 2 3 4 5 6 7 | Camera: your eyes, CCTV corner, chase, orbit, top down, free, your path |
| Tab | Follow Karen or yourself |
| Right mouse (hold) | Free camera: look around |
| W A S D / Q E | Free camera: move, and down or up (Left Shift: faster) |
| Mouse wheel | Free camera: how fast it flies |
| Z / X | Free camera: zoom in or out |
| F | Depth of field on or off |
| K | Add the camera as it is now to your path (saved next to the recording) |
| Left Shift + K | Take the last keyframe off your path |
| M | Her mind on or off |
| B / G / V / N / T | Her belief map, her guess, her view cone, sound rings, her thought log |
| H | Hide or show the timeline |
| F1 | These keys |
| Backspace | Leave the replay |

## Clips

| Key | What it does |
|---|---|
| F7 | Mark this moment for a clip; a tick shows for a second |
| Left Shift + F7 | Mark a bug at this moment (in a playtest build, then say what went wrong) |

## Settings (Esc)

- **Sound**: **all sounds** at once, then effects, Karen (the sounds of her tricks), music (the radio) and announcements (the PA). A sample plays when you let go of a slider.
- **Display**: resolution, full screen, quality (Low, Medium, High, Very High), **Film grain and vignette** and **Show FPS**. High, the default, draws up to about 1440p and stretches it to the screen, without ambient occlusion; Very High draws every pixel, with ambient occlusion; Medium and Low draw fewer pixels and scale up with FSR (the owner's calls of 30 November, [CHANGELOG](../CHANGELOG.md)).
- **Mouse**: sensitivity, and **Camera motion**: the head bob timed to your steps, a slightly wider view while sprinting and a light smoothing of the mouse, all on or all off (on by default).
- **Webcam blinking**: a switch. Off stops the camera helper at once; on opens the same panel as F8 at its consent page. The shift pauses while the panel is open.
- Along the bottom: **Resume**, **Restart shift** (the store resets and the same shift begins again; Karen still remembers earlier shifts), **Main menu** and **Quit**. Restart and Main menu ask first.

The game pauses while the menu is open, and your choices are remembered.

## Developer only

In the Unity editor and development builds, **V on the F1 map** toggles Karen's footsteps and floor cone (F3 until the squashed keys, 0.5.2 C11.16).
**G on the F1 map** opens the list that forces one of her tricks (and frees the mouse for its buttons).
**L on the F1 map** cuts the store's power.
It starts off each Play session. It is absent from release builds and is not a player setting.
The cone is blue on her rounds, orange while investigating and red while hunting or seeing you.
Player replays omit her footsteps and floor cone.

### In a sandbox

The editor's sandboxes only (`Controls.Developer`), never the game:

| Key | What it does |
|---|---|
| F5 | Start her, or freeze her where she is |
| F6 | Restart: back to her spot, frozen |
| P | Mini store: start her, or freeze her (F5 without the Fn key) |
| F4 | Hide the sandbox's indicators, or show them again |
| [ ] | Tricks sandbox: choose a trick |
| Return | Tricks sandbox: fire the chosen trick |
