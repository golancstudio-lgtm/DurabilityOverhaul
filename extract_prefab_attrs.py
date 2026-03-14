"""
Outputs GauntletPrefabsUI_API.md with only the Quick reference – common layout/sizing attributes.
"""
from pathlib import Path

OUTPUT_MD = Path(__file__).parent / "GauntletPrefabsUI_API.md"

CONTENT = """# Gauntlet UI Prefabs – Attribute API

Quick reference for common layout/sizing attributes (usable literal values only).

---

## Quick reference – common layout/sizing attributes

| Attribute | Available values |
|-----------|------------------|
| **WidthSizePolicy** | `CoverChildren`, `Fixed`, `StretchToParent` |
| **HeightSizePolicy** | `CoverChildren`, `Fixed`, `StretchToParent` |
| **HorizontalAlignment** | `Center`, `Left`, `Right` |
| **VerticalAlignment** | `Bottom`, `Center`, `Top` |
| **StackLayout.LayoutMethod** | `HorizontalCentered`, `HorizontalLeftToRight`, `HorizontalRightToLeft`, `HorizontalSpaced`, `VerticalBottomToTop`, `VerticalCentered`, `VerticalTopToBottom` |
| **ClipContents** | `false`, `true` |
| **BrushValueType** | `Height`, `Width` |
| **BrushLayer** | `Available`, `Default`, `DefaultFill`, `Frame`, `HorizontalTop`, `Pressed`, `PressedLayer`, `VerticalLeft` |
| **ScopeMovements** | `Horizontal`, `Vertical` |
| **AlternateScopeMovements** | `Horizontal`, `Vertical` |
| **AlignmentAxis** | `Horizontal`, `Vertical` |
| **HasCircularMovement** | `false`, `true` |
"""


def main():
    OUTPUT_MD.write_text(CONTENT.strip() + "\n", encoding="utf-8")
    print(f"Written: {OUTPUT_MD}")


if __name__ == "__main__":
    main()
