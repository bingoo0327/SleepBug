# -*- coding: utf-8 -*-
"""Generate 256x256 dark silhouette placeholder PNGs for depth wonders.

画布规范（与正式美术一致）：
  - 必须正方 256×256，透明底
  - 主体居中或偏构图均可，勿导出非正方形（否则贴方片会变形）
  - 批量规范化已有图：normalize_wonder_to_256.py
"""
from __future__ import print_function
import os
import hashlib
from PIL import Image, ImageDraw

OUT = os.path.join(
    os.path.dirname(__file__),
    "..",
    "Assets",
    "Resources",
    "UI",
    "Wonders",
)

# id -> shape hint (ship / rock / plant / structure / glow / bone / abstract)
WONDERS = [
    ("wonder_sl_reefflat", "rock"),
    ("wonder_sl_rock", "rock"),
    ("wonder_sl_kelp", "plant"),
    ("wonder_sl_net", "net"),
    ("wonder_sl_wreck_s", "ship"),
    ("wonder_sl_zhenghe", "ship"),
    ("wonder_sl_silverfleet", "chest"),
    ("wonder_sl_maryrose", "ship"),
    ("wonder_sl_coralglow", "glow"),
    ("wonder_sl_coral", "coral"),
    ("wonder_dn_buoy", "buoy"),
    ("wonder_dn_rope", "rope"),
    ("wonder_dn_container", "box"),
    ("wonder_dn_raft", "raft"),
    ("wonder_dn_whalefall", "bone"),
    ("wonder_dn_kursk", "sub"),
    ("wonder_dn_lusitania", "ship"),
    ("wonder_dn_anchor", "anchor"),
    ("wonder_dn_icecrystal", "crystal"),
    ("wonder_dn_irongang", "wreck"),
    ("wonder_tw_freighter", "ship"),
    ("wonder_tw_cablenet", "net"),
    ("wonder_tw_divebell", "bell"),
    ("wonder_tw_plane", "plane"),
    ("wonder_tw_flydutch", "ship"),
    ("wonder_tw_blackbeard", "ship"),
    ("wonder_tw_bigbone", "bone"),
    ("wonder_tw_lighthouse", "tower"),
    ("wonder_tw_bermuda", "fleet"),
    ("wonder_tw_pirate", "ship"),
    ("wonder_ut_ridge", "rock"),
    ("wonder_ut_coldseep", "bubbles"),
    ("wonder_ut_sulfur", "rock"),
    ("wonder_ut_rig", "rig"),
    ("wonder_ut_blacksmoker", "chimney"),
    ("wonder_ut_bismarck", "ship"),
    ("wonder_ut_lavadome", "dome"),
    ("wonder_ut_glowcrack", "crack"),
    ("wonder_ut_titanic", "ship"),
    ("wonder_ut_volcano", "volcano"),
    ("wonder_mn_saltsnow", "snow"),
    ("wonder_mn_brokenchain", "chain"),
    ("wonder_mn_probe", "probe"),
    ("wonder_mn_fossilwall", "wall"),
    ("wonder_mn_titanchest", "chest"),
    ("wonder_mn_cablearray", "cables"),
    ("wonder_mn_monolith", "monolith"),
    ("wonder_mn_coldwar", "array"),
    ("wonder_mn_atlantis", "gate"),
    ("wonder_mn_beacon", "tower"),
    ("wonder_ab_pillar", "pillar"),
    ("wonder_ab_sulfide", "dome"),
    ("wonder_ab_nodule", "nodules"),
    ("wonder_ab_templesock", "base"),
    ("wonder_ab_seashell", "shell"),
    ("wonder_ab_pyramid", "pyramid"),
    ("wonder_ab_columns", "columns"),
    ("wonder_ab_leviabone", "bone"),
    ("wonder_ab_meteor", "crater"),
    ("wonder_ab_heart", "heart"),
    ("wonder_sf_reefedge", "rock"),
    ("wonder_sf_buoy", "buoy"),
    ("wonder_sf_foam", "foam"),
    ("wonder_sf_sail", "sail"),
    ("wonder_sf_fishfire", "lights"),
    ("wonder_sf_mast", "mast"),
    ("wonder_sf_spray", "spray"),
    ("wonder_sf_islet", "island"),
    ("wonder_sf_homelight", "lights"),
    ("wonder_sf_daybreak", "sun"),
]

SIZE = 256
# white fill + alpha；运行时乘深海 tint 成暗色剪影
FILL = (255, 255, 255, 235)


def seed_offset(name):
    h = hashlib.md5(name.encode("utf-8")).hexdigest()
    return int(h[:4], 16) % 17 - 8


def draw_shape(draw, kind, ox, oy):
    s = SIZE
    c = FILL
    if kind == "ship":
        hull = [(40 + ox, 150 + oy), (216 + ox, 150 + oy), (200 + ox, 190 + oy), (56 + ox, 190 + oy)]
        draw.polygon(hull, fill=c)
        draw.rectangle([110 + ox, 70 + oy, 130 + ox, 150 + oy], fill=c)
        draw.polygon([(130 + ox, 70 + oy), (190 + ox, 110 + oy), (130 + ox, 120 + oy)], fill=c)
    elif kind == "rock":
        pts = [(30 + ox, 180 + oy), (70 + ox, 90 + oy), (140 + ox, 70 + oy),
               (210 + ox, 100 + oy), (230 + ox, 190 + oy), (50 + ox, 200 + oy)]
        draw.polygon(pts, fill=c)
    elif kind == "plant":
        for i, x in enumerate([60, 100, 140, 180, 210]):
            tip = 40 + (i % 3) * 12 + oy
            draw.polygon([(x + ox, 210 + oy), (x - 14 + ox, tip), (x + 14 + ox, tip + 20)], fill=c)
    elif kind == "net":
        for y in range(50, 210, 22):
            draw.line([(40 + ox, y + oy), (216 + ox, y + oy)], fill=c, width=3)
        for x in range(50, 210, 22):
            draw.line([(x + ox, 50 + oy), (x + ox, 210 + oy)], fill=c, width=3)
    elif kind == "chest":
        draw.rectangle([70 + ox, 110 + oy, 186 + ox, 190 + oy], fill=c)
        draw.rectangle([80 + ox, 90 + oy, 176 + ox, 120 + oy], fill=c)
        draw.ellipse([118 + ox, 130 + oy, 138 + ox, 150 + oy], fill=(0, 0, 0, 0))
    elif kind == "coral":
        for x, h in [(70, 120), (110, 160), (150, 140), (190, 110)]:
            draw.ellipse([x - 18 + ox, 200 - h + oy, x + 18 + ox, 210 + oy], fill=c)
            draw.ellipse([x - 28 + ox, 90 + oy, x + 8 + ox, 130 + oy], fill=c)
    elif kind == "glow":
        draw.ellipse([48 + ox, 70 + oy, 208 + ox, 210 + oy], fill=c)
        draw.ellipse([90 + ox, 100 + oy, 166 + ox, 176 + oy], fill=(0, 0, 0, 0))
    elif kind == "buoy":
        draw.ellipse([95 + ox, 60 + oy, 160 + ox, 130 + oy], fill=c)
        draw.rectangle([118 + ox, 125 + oy, 138 + ox, 210 + oy], fill=c)
    elif kind == "rope":
        for i in range(6):
            x0 = 80 + i * 8 + ox
            draw.arc([x0, 40 + oy, x0 + 40, 220 + oy], 200, 340, fill=c, width=6)
    elif kind == "box":
        draw.rectangle([50 + ox, 90 + oy, 140 + ox, 180 + oy], fill=c)
        draw.rectangle([120 + ox, 70 + oy, 210 + ox, 160 + oy], fill=c)
    elif kind == "raft":
        draw.polygon([(40 + ox, 140 + oy), (216 + ox, 130 + oy), (210 + ox, 170 + oy), (50 + ox, 180 + oy)], fill=c)
        draw.line([(80 + ox, 140 + oy), (70 + ox, 80 + oy)], fill=c, width=8)
    elif kind == "bone":
        draw.ellipse([40 + ox, 90 + oy, 100 + ox, 150 + oy], fill=c)
        draw.ellipse([156 + ox, 90 + oy, 216 + ox, 150 + oy], fill=c)
        draw.rectangle([80 + ox, 110 + oy, 176 + ox, 130 + oy], fill=c)
        for x in range(90, 170, 20):
            draw.rectangle([x + ox, 130 + oy, x + 10 + ox, 190 + oy], fill=c)
    elif kind == "sub":
        draw.ellipse([40 + ox, 100 + oy, 216 + ox, 170 + oy], fill=c)
        draw.rectangle([150 + ox, 70 + oy, 175 + ox, 110 + oy], fill=c)
        draw.polygon([(40 + ox, 120 + oy), (20 + ox, 135 + oy), (40 + ox, 150 + oy)], fill=c)
    elif kind == "anchor":
        draw.rectangle([118 + ox, 50 + oy, 138 + ox, 160 + oy], fill=c)
        draw.ellipse([95 + ox, 40 + oy, 161 + ox, 80 + oy], fill=c)
        draw.arc([60 + ox, 120 + oy, 196 + ox, 220 + oy], 0, 180, fill=c, width=14)
    elif kind == "crystal":
        for x in [70, 110, 150, 190]:
            draw.polygon([(x + ox, 200 + oy), (x - 20 + ox, 100 + oy), (x + 20 + ox, 100 + oy)], fill=c)
            draw.polygon([(x + ox, 100 + oy), (x - 12 + ox, 50 + oy), (x + 12 + ox, 50 + oy)], fill=c)
    elif kind == "wreck":
        draw.polygon([(30 + ox, 160 + oy), (200 + ox, 120 + oy), (220 + ox, 180 + oy), (50 + ox, 200 + oy)], fill=c)
        draw.rectangle([90 + ox, 70 + oy, 110 + ox, 150 + oy], fill=c)
        draw.rectangle([150 + ox, 90 + oy, 170 + ox, 140 + oy], fill=c)
    elif kind == "bell":
        draw.ellipse([70 + ox, 70 + oy, 186 + ox, 190 + oy], fill=c)
        draw.rectangle([118 + ox, 50 + oy, 138 + ox, 80 + oy], fill=c)
    elif kind == "plane":
        draw.polygon([(40 + ox, 130 + oy), (200 + ox, 110 + oy), (210 + ox, 140 + oy), (50 + ox, 155 + oy)], fill=c)
        draw.polygon([(100 + ox, 120 + oy), (140 + ox, 40 + oy), (155 + ox, 50 + oy), (130 + ox, 125 + oy)], fill=c)
    elif kind == "tower":
        draw.polygon([(90 + ox, 210 + oy), (100 + ox, 50 + oy), (156 + ox, 50 + oy), (166 + ox, 210 + oy)], fill=c)
        draw.rectangle([110 + ox, 30 + oy, 146 + ox, 55 + oy], fill=c)
    elif kind == "fleet":
        for i, x in enumerate([40, 100, 160]):
            y = 130 + i * 10
            draw.polygon([(x + ox, y + oy), (x + 70 + ox, y + oy), (x + 60 + ox, y + 30 + oy), (x + 10 + ox, y + 30 + oy)], fill=c)
            draw.rectangle([x + 30 + ox, y - 40 + oy, x + 40 + ox, y + oy], fill=c)
    elif kind == "bubbles":
        for r, xy in [(18, (80, 160)), (12, (120, 100)), (22, (170, 140)), (10, (100, 60)), (16, (190, 80))]:
            draw.ellipse([xy[0] - r + ox, xy[1] - r + oy, xy[0] + r + ox, xy[1] + r + oy], fill=c)
    elif kind == "rig":
        draw.line([(60 + ox, 210 + oy), (100 + ox, 50 + oy)], fill=c, width=10)
        draw.line([(196 + ox, 210 + oy), (156 + ox, 50 + oy)], fill=c, width=10)
        draw.line([(80 + ox, 90 + oy), (176 + ox, 90 + oy)], fill=c, width=8)
        draw.rectangle([118 + ox, 50 + oy, 138 + ox, 210 + oy], fill=c)
    elif kind == "chimney":
        draw.polygon([(90 + ox, 210 + oy), (110 + ox, 80 + oy), (146 + ox, 80 + oy), (166 + ox, 210 + oy)], fill=c)
        draw.ellipse([100 + ox, 40 + oy, 156 + ox, 100 + oy], fill=c)
    elif kind == "dome":
        draw.pieslice([50 + ox, 80 + oy, 206 + ox, 220 + oy], 180, 360, fill=c)
        draw.rectangle([50 + ox, 148 + oy, 206 + ox, 210 + oy], fill=c)
    elif kind == "crack":
        draw.polygon([(110 + ox, 30 + oy), (140 + ox, 30 + oy), (160 + ox, 220 + oy), (90 + ox, 220 + oy)], fill=c)
    elif kind == "volcano":
        draw.polygon([(30 + ox, 210 + oy), (100 + ox, 70 + oy), (156 + ox, 70 + oy), (226 + ox, 210 + oy)], fill=c)
        draw.ellipse([105 + ox, 50 + oy, 151 + ox, 90 + oy], fill=c)
    elif kind == "snow":
        for x, y in [(60, 60), (120, 90), (180, 50), (90, 140), (160, 160), (200, 120)]:
            draw.ellipse([x + ox, y + oy, x + 14 + ox, y + 14 + oy], fill=c)
    elif kind == "chain":
        for i in range(5):
            y = 40 + i * 36
            draw.ellipse([100 + ox, y + oy, 156 + ox, y + 40 + oy], outline=c, width=10)
    elif kind == "probe":
        draw.ellipse([70 + ox, 70 + oy, 186 + ox, 186 + oy], fill=c)
        draw.rectangle([118 + ox, 40 + oy, 138 + ox, 80 + oy], fill=c)
    elif kind == "wall":
        draw.rectangle([40 + ox, 50 + oy, 216 + ox, 210 + oy], fill=c)
        for y in range(70, 200, 30):
            draw.line([(50 + ox, y + oy), (206 + ox, y + oy)], fill=(0, 0, 0, 40), width=2)
    elif kind == "cables":
        for i in range(5):
            y = 70 + i * 28
            draw.arc([30 + ox, y + oy, 226 + ox, y + 80 + oy], 200, 340, fill=c, width=7)
    elif kind == "monolith":
        draw.rectangle([90 + ox, 40 + oy, 166 + ox, 220 + oy], fill=c)
    elif kind == "array":
        for x in [50, 100, 150, 200]:
            draw.rectangle([x + ox, 80 + oy, x + 20 + ox, 200 + oy], fill=c)
            draw.ellipse([x - 6 + ox, 60 + oy, x + 26 + ox, 90 + oy], fill=c)
    elif kind == "gate":
        draw.rectangle([50 + ox, 60 + oy, 80 + ox, 210 + oy], fill=c)
        draw.rectangle([176 + ox, 60 + oy, 206 + ox, 210 + oy], fill=c)
        draw.rectangle([50 + ox, 60 + oy, 206 + ox, 90 + oy], fill=c)
    elif kind == "pillar":
        draw.rectangle([100 + ox, 40 + oy, 156 + ox, 210 + oy], fill=c)
        draw.ellipse([90 + ox, 30 + oy, 166 + ox, 60 + oy], fill=c)
    elif kind == "nodules":
        for x, y, r in [(70, 160, 28), (130, 140, 22), (180, 170, 26), (100, 100, 18), (160, 100, 20)]:
            draw.ellipse([x - r + ox, y - r + oy, x + r + ox, y + r + oy], fill=c)
    elif kind == "base":
        draw.polygon([(40 + ox, 180 + oy), (216 + ox, 180 + oy), (190 + ox, 210 + oy), (66 + ox, 210 + oy)], fill=c)
        draw.rectangle([90 + ox, 100 + oy, 166 + ox, 180 + oy], fill=c)
    elif kind == "shell":
        draw.pieslice([40 + ox, 60 + oy, 216 + ox, 220 + oy], 200, 340, fill=c)
        draw.arc([70 + ox, 90 + oy, 186 + ox, 190 + oy], 210, 330, fill=(0, 0, 0, 0), width=8)
    elif kind == "pyramid":
        draw.polygon([(128 + ox, 40 + oy), (30 + ox, 210 + oy), (226 + ox, 210 + oy)], fill=c)
    elif kind == "columns":
        for x in [50, 100, 150, 200]:
            draw.rectangle([x + ox, 70 + oy, x + 24 + ox, 210 + oy], fill=c)
            draw.ellipse([x - 4 + ox, 55 + oy, x + 28 + ox, 80 + oy], fill=c)
    elif kind == "crater":
        draw.ellipse([40 + ox, 70 + oy, 216 + ox, 210 + oy], fill=c)
        draw.ellipse([90 + ox, 110 + oy, 166 + ox, 170 + oy], fill=(0, 0, 0, 0))
    elif kind == "heart":
        draw.ellipse([60 + ox, 70 + oy, 140 + ox, 150 + oy], fill=c)
        draw.ellipse([116 + ox, 70 + oy, 196 + ox, 150 + oy], fill=c)
        draw.polygon([(70 + ox, 120 + oy), (128 + ox, 210 + oy), (186 + ox, 120 + oy)], fill=c)
    elif kind == "foam":
        for x, y, r in [(70, 150, 30), (120, 130, 36), (170, 155, 28), (100, 180, 22)]:
            draw.ellipse([x - r + ox, y - r + oy, x + r + ox, y + r + oy], fill=c)
    elif kind == "sail":
        draw.rectangle([118 + ox, 50 + oy, 132 + ox, 200 + oy], fill=c)
        draw.polygon([(132 + ox, 55 + oy), (210 + ox, 120 + oy), (132 + ox, 150 + oy)], fill=c)
        draw.polygon([(50 + ox, 180 + oy), (206 + ox, 175 + oy), (200 + ox, 200 + oy), (56 + ox, 205 + oy)], fill=c)
    elif kind == "lights":
        for x in [60, 100, 140, 180, 210]:
            draw.ellipse([x + ox, 140 + oy, x + 16 + ox, 156 + oy], fill=c)
            draw.rectangle([x + 5 + ox, 156 + oy, x + 11 + ox, 190 + oy], fill=c)
    elif kind == "mast":
        draw.rectangle([120 + ox, 40 + oy, 136 + ox, 210 + oy], fill=c)
        draw.polygon([(136 + ox, 50 + oy), (200 + ox, 100 + oy), (136 + ox, 110 + oy)], fill=c)
    elif kind == "spray":
        for i in range(8):
            x = 40 + i * 24
            draw.polygon([(x + ox, 160 + oy), (x + 10 + ox, 80 + oy + (i % 3) * 15), (x + 20 + ox, 160 + oy)], fill=c)
    elif kind == "island":
        draw.ellipse([40 + ox, 130 + oy, 216 + ox, 210 + oy], fill=c)
        draw.polygon([(90 + ox, 140 + oy), (120 + ox, 70 + oy), (150 + ox, 140 + oy)], fill=c)
        draw.polygon([(140 + ox, 140 + oy), (170 + ox, 90 + oy), (190 + ox, 140 + oy)], fill=c)
    elif kind == "sun":
        draw.ellipse([70 + ox, 70 + oy, 186 + ox, 186 + oy], fill=c)
        for a in range(0, 360, 30):
            import math
            rad = math.radians(a)
            x0 = int(128 + 70 * math.cos(rad)) + ox
            y0 = int(128 + 70 * math.sin(rad)) + oy
            x1 = int(128 + 100 * math.cos(rad)) + ox
            y1 = int(128 + 100 * math.sin(rad)) + oy
            draw.line([(x0, y0), (x1, y1)], fill=c, width=8)
    else:
        draw.ellipse([60 + ox, 60 + oy, 196 + ox, 196 + oy], fill=c)


def make_meta(path, guid):
    # DefaultTextureImporter as Sprite, alpha, no mip, FullRect-ish
    text = """fileFormatVersion: 2
guid: %s
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 512
  textureSettings:
    serializedVersion: 2
    filterMode: 1
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 256
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 3
    buildTarget: WebGL
    maxTextureSize: 256
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 1
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: %s
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName: 
  pSDRemoveMatte: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
""" % (guid, guid.replace("-", "")[:32] if False else guid[:32])
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write(text)


def main():
    out = os.path.normpath(OUT)
    os.makedirs(out, exist_ok=True)
    n = 0
    for wid, kind in WONDERS:
        img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
        draw = ImageDraw.Draw(img)
        ox = seed_offset(wid)
        oy = seed_offset(wid + kind)
        draw_shape(draw, kind, ox, oy)
        png = os.path.join(out, wid + ".png")
        img.save(png, "PNG")
        # stable guid from id
        h = hashlib.md5(("SleepBugWonder/" + wid).encode("utf-8")).hexdigest()
        make_meta(png + ".meta", h)
        n += 1
        print("OK", wid, kind)
    print("DONE", n, "->", out)


if __name__ == "__main__":
    main()
