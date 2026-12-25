# MEHR-CS-1: canonical coordinate system

Status: **proposed, implemented in code, validated by CI**. Approval of this document is a
prerequisite for Task 002 (anatomical production standards).

The goal is narrow: any anatomical structure produced by any tool, at any time, must land in a
Unity scene in the right place, at the right size, facing the right way, without anyone
re-deciding axis conventions per asset.

## 1. Patient position and axes

The reference patient is **supine** (lying on the back, face up) on the operating table, with
the cranial direction along the table.

| Direction | Unity world axis | Meaning |
| --- | --- | --- |
| Patient **right** | `+X` | towards the patient's right hand (`-X` = patient left) |
| Patient **anterior** | `+Y` | ventral, out of the chest, i.e. world up for a supine patient |
| Patient **superior** | `+Z` | cranial (`-Z` = inferior, towards the feet) |

This is the **RAS** convention (Right, Anterior, Superior) expressed in Unity's left-handed,
Y-up world. RAS was chosen deliberately:

- It is the convention radiology and neuroimaging already use (DICOM patient coordinates,
  NIfTI). Any atlas, segmentation or measurement that arrives as RAS needs no axis guessing.
- Anatomical right and left stay a *patient* property, not a viewer property: `+X` is always the
  patient's right, whichever way the camera looks.
- Superior being horizontal matches the supine OR table, which is the physical setup of every
  MEHR scenario.

Consequences worth stating once:

- "Left" and "right" in MEHR always mean **patient** left and right. UI, camera and mirror views
  never redefine them.
- A structure on the patient's right has a **positive** `x`.
- The camera looks at the patient from whatever side the scenario needs; the frame does not move.

## 2. Units and scale

- One Unity unit = **one metre**. One Blender unit = one metre (`unit_settings.scale_length = 1.0`).
- Assets are stored at **real anatomical scale**. No 0.01 or 100 scale factors anywhere in the
  chain; a 12 mm appendix is 0.012 units long.
- Anatomical coordinates are therefore the world position itself: `(x, y, z)` in metres equals
  `(right, anterior, superior)`.

## 3. Origin and reference landmarks

World origin `(0,0,0)`:

- `x = 0`: midsagittal plane (the patient's midline).
- `y = 0`: the **table surface** (the dorsal contact plane), not the skin surface.
- `z = 0`: the transverse plane through the **midpoint of the inter-ASIS line** (the line joining
  the two anterior superior iliac spines), projected onto the table.

Why the ASIS midpoint rather than the umbilicus:

- It is a bony landmark that can be located on any patient model and on any atlas reference,
  independent of body habitus. The umbilicus varies with fat distribution.
- McBurney's point, the landmark of the first scenario, is defined relative to the ASIS line, so
  the origin and the surgical target share a reference.
- It is the landmark a surgeon would use to orient on the table.

Secondary references, recorded in the scene but not the origin: umbilicus, xiphoid process,
pubic symphysis, table edge.

Note: the origin definition is an **engineering convention** for asset assembly. It is not a
clinical claim, and no clinical measurement should be derived from it without review.

## 4. Anatomical planes

| Plane | Definition in MEHR-CS-1 | Normal |
| --- | --- | --- |
| Sagittal (midsagittal at `x = 0`) | `x = const` | `+X` |
| Coronal | `y = const` | `+Y` |
| Transverse (axial) | `z = const` | `+Z` |

Sections used by the first scenario (open appendectomy): the McBurney incision lies oblique in
the right lower quadrant, crossing the transverse plane below the ASIS level; the peritoneum is
entered through the abdominal wall along that oblique line.

## 5. Asset origin and pivot convention

- Every anatomical asset has its pivot at its **anatomical origin landmark**, not at its
  bounding-box centre: a vessel at its proximal ostium, a muscle at its proximal attachment, an
  organ at its hilum where one exists.
- The landmark chosen for each structure is recorded in its metadata asset
  (`AnatomicalAssetMetadata.notes` until the field set is extended in Task 002).
- Local axes of an asset are **parallel to the canonical world axes**; the root rotation of every
  imported asset is identity. This keeps transforms to pure translation, which makes assembly
  errors visible and diffable.
- No per-asset rotation is ever baked to "make it look right" in Unity. If an asset arrives
  rotated, the correction belongs in the Blender source or in the export step, never in a
  hand-edited Unity transform.

## 6. Blender and glTF mapping

Blender is right-handed with Z up. The MEHR source frame in Blender is:

| Direction | Blender axis |
| --- | --- |
| Patient superior | `+Z` |
| Patient anterior | `+Y` |
| Patient **left** | `+X` (so patient right is `-X`) |

Blender's glTF exporter converts to glTF's Y-up right-handed space:
`(x, y, z)_glTF = (x, z, -y)_Blender`. In glTF the frame becomes `+X` = patient left,
`+Y` = superior, `+Z` = anterior.

Unity's glTF importers do not all agree on the handedness fix, so MEHR does not trust the
importer. The pipeline **measures** what arrived and applies a correction rotation computed from
the measurement (`AxisInterchangeValidation`), then re-measures. The correction is reported per
run in `ci-out/axis-correction.txt`. If the measurement shows a mirrored frame (determinant -1),
the run fails: a mirror cannot be repaired by rotation and must be fixed at the source.

## 7. Validation procedure (what the CI actually does)

1. Blender builds the axis test asset headless from a script, twice, and the two GLB files must
   be byte-identical (determinism).
2. A stdlib-only validator walks the GLB node graph and checks each marker's world position in
   glTF space against the expected value, and that the asset carries `mehr_convention =
   MEHR-CS-1`.
3. Unity imports the same GLB with the project's importer, instantiates it, measures the six tip
   markers, computes the frame determinant, applies the correction, re-measures and requires at
   most 1 degree of angular error and 1 mm of distance error.
4. The measured positions also prove scale: the markers sit at 0.60, 0.30, 0.40, 0.20, 0.35 and
   0.45 metres from the origin, so a 100x or 0.01x unit error cannot pass.

The test asset is not anatomy. It is a frame of asymmetric bars: asymmetry is what makes a mirror
or a 180 degree error detectable at all.
