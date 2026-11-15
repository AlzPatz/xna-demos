# Ape2D canvas and 3D camera (reference only)

Copied read-only from the original PhonoJack/Ape2D source (2010) so a run can port PhonoJack's level-start
3D canvas swing faithfully. Ape2D itself is out of scope; these files are reference, not built.

- Camera3D.cs: the perspective camera (view/projection, its movement).
- BaseCanvasManager.cs, GameCanvasManager.cs, FrontEndCanvasManager.cs: canvases rendered to targets and placed as quads in 3D, and the camera swing between them.
- Engine.cs: loads the start and game camera position/focus from legacy/PhonoJack/Beat/Content/ConfigFiles/System/Camera3D.xml and owns lookatgame.
- RenderEngine.cs: how canvases are drawn to their render targets and then the 3D scene composed.

Cleaning: copyright name changed to AlzPatz; nothing else needed (grepped for swearing, credentials, addresses).
