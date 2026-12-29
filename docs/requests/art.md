# Art: the ten worst (from the packed models, front and back, 7 sheets of all 231; I looked closely at three of the sheets)

Kit now draws both sides, so none of this shows as a hole any more; it costs some speed and the shade baked into those faces is wrong. Overall the level is high. Nearly all faults are the same one: **a face that only exists from one side**. The look sheet shows both sides, the game culls the back. `build/pipeline/sheets.sh` draws every packed model with missing backs in magenta into `build/ram/sheet*.png`.

1. **plug_ring**: the whole ring is inside out (normals and winding point inwards). It is the thing you heave in the ending. Turn the outline round or negate normals.
2. **shell_giant**: both shells inside out as well, only the mouth and the pearl are right.
3. **quay_seg**: the end walls are missing; you look into a hollow quay wherever a row of them stops. Close both ends.
4. **bunting**: flags only exist from behind.
5. **flagpole**: the flag only exists from the front.
6. **fountain**: water discs in the two upper bowls face down.
7. **screw_wind**: four of the sails and part of the screw vanish from behind.
8. **basket**: the cloth hanging over the front is missing from the front.
9. **grass_tuft, flowers, planter, bush, kelp_b**: half of the blades and nearly all petals are one-sided; seen in hundreds.
10. **galleon, angler, jelly_a, jelly_b**: main sail, fins and mouth arms are one-sided.
Also small: weed strands on anchors, rocks, plug, propeller and cannon; bilge (rings under the pistons), boat (one long rail), bicycle (rear mudguard).

Heavy for what they are (triangles after baking): cathedral 99k, barge 94k, raft 75k, moon 51k, warehouse 41k, house-sized things should be 4-12k. `folk_*_far` have 4-5k, the plan was about 10% of the near ones.
