# Directing believable characters for Kehai

Start with the distance across the checkout counter. Pick a frame from *The Closing Shift* where you like how a person looks. Beside it, put a photo that shows the haircut or expression you want. Give each reference one job. “Use the game frame for how much detail survives at this distance. Use the photo for how the upper lid covers the iris.” This gives the artist two decisions they can act on. [Chilla’s Art’s trailer and screenshots](https://store.steampowered.com/app/1843090/)

## A short reading and viewing order

| Skill | What to look for | Exercise you can do on paper |
| --- | --- | --- |
| Face proportions | In Blender Studio’s *Design Sculpting*, look at how changing the main forms gives an existing head a new identity. [Read the illustrated guide](https://studio.blender.org/training/realistic-human-research/design-sculpting/) | Trace the forehead, nose, lips and chin on a profile photo. Circle the one angle that gives this person their profile. Compare it with a current Kehai profile. |
| Deciding what to model | Grant Abbitt builds a head and body from simple shapes, then paints a separate texture. Watch where he adds geometry around the nose. [Watch the modeling lesson](https://www.youtube.com/watch?v=uIHuqFLa_X0) · [Watch the painting lesson](https://www.youtube.com/watch?v=R76e7CQ3D7s) | Shrink your reference to the size of the customer on screen. List one feature that changes the outline and one that survives as a patch of color. Model the first and try painting the second. |
| Hair and clothes | Snow’s hair study shows how a few solid locks describe the hairstyle. The outfit study shows the same character in clothing. [Inspect the hair](https://studio.blender.org/training/stylized-character-workflow/9-hair-retopology/) · [See the outfit sculpt and pose test](https://studio.blender.org/training/stylized-character-workflow/chapter/snow-character-development/) | Trace the hair as a single dark shape, then mark the part, the fringe and the largest overlap. On your own shirt photo, mark where the cloth hangs from a shoulder and bunches inside a bent elbow. |
| A face that moves | *Retopology* means arranging the mesh edges so a surface can bend. Rain’s illustrated study shows the paths around the eyes and mouth, then tests opening and closing them. [See Blender Studio’s face and body study](https://studio.blender.org/training/stylized-character-workflow/5d52987f1afa2dafe69820c9/) | Pause a phone video halfway through a blink. Trace the upper and lower lid against the eyeball. Use that frame to judge Karen looking down at the till. |
| Skin, cloth and store lighting | In Unity’s URP Lit material, smoothness controls how sharp a highlight appears. Look for the change from a soft highlight on cotton to a small bright reflection on the eye. [Read Unity’s Lit material reference](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/lit-shader.html) | Compare the same customer under diffuse daylight and an overhead shop light. Record where the cheek, nose and collar separate from each other. Keep the camera and pose fixed. |

## Try giving feedback on the existing renders

Open `Builds/Design Review/Characters` in the main project folder. The model notes describe an existing MakeHuman-based face and rig, fitted clothes, and blink and gaze controls. Two pictures let you practice deciding what to change before asking for another model.

- **Karen’s Unity portrait.** The lower edge of the fringe makes sharp points across the forehead. Cover the eyes with a finger and the outline still stands out. A focused request would be “Break the straight run above the eyebrows into overlapping locks. Show the same portrait with the original lighting so I can compare the forehead silhouette.”
- **Customers – on the sales floor.** Mori’s scarf and glasses and Nao’s diagonal bag strap distinguish them at aisle distance. Both stand with arms held away from the body and fingers spread. Ask for one natural action each, such as adjusting the bag strap or reaching for a packet. Judge the shoulders, sleeves and hands together.

## A brief for a future pass

> Show an adult customer who has just come off a shift. Across the counter, I want to notice heavy upper lids and a slightly uneven fringe. From the aisle I want to recognize the sloped shoulders and loose jacket. Use my first reference for the face, the second for the jacket fit and the game frame for the camera distance. First show the head and shoulders in plain gray, front, three-quarter and profile. Stop there for feedback.

Review the gray head against the profile tracing. Once the face and hair outline read, ask for flat colors and one everyday pose. Once the pose and outfit read, ask for the same view in neutral light and under Kehai’s aisle lights at the player’s usual distance. If the neutral view works and the store view loses the eyes, try one lighting or material change and repeat the same shot.
