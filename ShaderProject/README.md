# ImageFactory shaders

The `ImageFactory/Sprite` shader (`Assets/Shaders/IFSprite.shader`) draws images in Beat Saber 1.47+, which uses URP.
The original Unity 2019 shader in `sprite.assetbundle` no longer draws there.

- RGB is blended with the image's Source/Destination Blend settings (default One/Zero: opaque).
- Alpha is never written: Beat Saber turns framebuffer alpha into bloom, which blows images out to white.
- Depth is written, so UI behind an image can't draw over it.

The compiled bundle is embedded in the mod as `ImageFactory/Resources/imagefactory-shaders.bundle`.

To rebuild it (must use the game's Unity version, currently 6000.3.19f1), run:

    Unity.exe -batchmode -nographics -quit -projectPath <this folder> -executeMethod BuildShaderBundle.Run -out <dir>

then copy `<dir>/imagefactory-shaders` over `ImageFactory/Resources/imagefactory-shaders.bundle`.
