========================================================================
WELDING INVERTER MACHINE
========================================================================

Standalone industrial MIG/MAG welding inverter designed for URP. All
interactive parts are separated with properly aligned pivots and
accompanied by lightweight editor-and-runtime scripts.


1. HIERARCHY & PIVOTS (Anchor / Mesh)
------------------------------------------------------------------------
Interactive parts (control knobs and power switch) are structured using
an Anchor / Mesh hierarchy:

- *_Anchor : Empty transform holding the surface tilt and position
             relative to the main body.
- *_Mesh   : Child geometry with zeroed local transforms (0, 0, 0).
             Rotate this object around its local Y-axis (Vector3.up)
             for clean, wobble-free animation.


2. SNAP SOCKETS (Socket_*)
------------------------------------------------------------------------
Dedicated empty transforms (Socket_*) are placed at the front and rear
connection ports (bayonet jacks and 6-pin control port).

- Alignment Rule : The local +Y axis of every socket points outward
                   along the connection/cable direction.
- Quick Assembly : Parent compatible plug prefabs to a target Socket_*
                   and reset local Position and Rotation to (0, 0, 0)
                   for instant alignment.


3. INCLUDED SCRIPTS (namespace DC.WeldingInverter)
------------------------------------------------------------------------
Both scripts use [ExecuteAlways], allowing you to adjust display values
and part rotations directly in the Inspector without entering Play Mode,
as well as via code at runtime.

[ SegmentDisplay ]
Controls 3-digit LED quad displays using MaterialPropertyBlock (no
material duplication).
- Value (int, 0-999)      : Sets the displayed number.
- HideLeadingZeros (bool) : Automatically disables unused left-hand
                            digit renderers (displays 85 instead of 085).

Code example:
    display.Value = 180;
    display.HideLeadingZeros = true;

[ PartRotator ]
Rotates interactive elements around their local Y-axis between defined
angle limits.
- NormalizedValue (float, 0.0-1.0) : Interpolates rotation between
                                     Min Angle and Max Angle.
- Min Angle / Max Angle (float)    : Rotation bounds in degrees.

Code example:
    rotator.NormalizedValue = 0.75f;
