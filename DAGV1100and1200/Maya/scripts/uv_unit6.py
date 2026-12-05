import maya.cmds as cmds
import maya.mel as mel
import maya.OpenMayaUI as omui
import os, shutil, json, traceback

try:
    from PySide6 import QtWidgets
    from shiboken6 import wrapInstance
except ImportError:
    from PySide2 import QtWidgets
    from shiboken2 import wrapInstance

ROOT = r"C:/GitHub/Essentials/DAGV1100and1200/Maya"
IMG = ROOT + "/images"
CAP = IMG + "/Unit6"
LOG = ROOT + "/scripts/uv_unit6_log.txt"
STATE = ROOT + "/scripts/uv_unit6_materials.json"

MODELS = [
    # (scene node, label, assignment)
    ("Fireplace", "Fireplace", "6A"),
    ("Sofa", "Couch", "6A"),
    ("Pillow", "Pillow", "6A"),
    ("Small_Coffe_Table", "SmallTable", "6A"),
    ("Candle", "Candle", "6A"),
    ("TV", "TV", "6B"),
    ("Remote", "Remote", "6B"),
    ("Pot", "Pot", "6B"),
    ("Planter", "Planter", "6B"),
    ("Side_Table", "SideTable", "6B"),
]

log = []
def L(msg):
    log.append(str(msg)); print(msg)

def grab_control(name, path):
    ptr = omui.MQtUtil.findControl(name)
    if ptr is None:
        ptr = omui.MQtUtil.findLayout(name)
    w = wrapInstance(int(ptr), QtWidgets.QWidget)
    QtWidgets.QApplication.processEvents()
    pix = w.grab()
    pix.save(path, "PNG")

def shape_of(obj):
    return [s for s in cmds.listRelatives(obj, shapes=True, fullPath=True) if not cmds.getAttr(s + ".intermediateObject")][0]

def out_of_range(obj):
    uvs = cmds.polyEditUV(obj + ".map[*]", q=True) or []
    for i in range(0, len(uvs), 2):
        u, v = uvs[i], uvs[i + 1]
        if u < -0.001 or u > 1.001 or v < -0.001 or v > 1.001:
            return True
    return False

def checker_sg():
    if cmds.objExists("UVChecker_SG"):
        return "UVChecker_SG"
    mat = cmds.shadingNode("lambert", asShader=True, name="UVChecker_MAT")
    chk = cmds.shadingNode("checker", asTexture=True, name="UVChecker_TEX")
    p2d = cmds.shadingNode("place2dTexture", asUtility=True, name="UVChecker_place2d")
    cmds.connectAttr(p2d + ".outUV", chk + ".uv")
    cmds.connectAttr(p2d + ".outUvFilterSize", chk + ".uvFilterSize")
    cmds.setAttr(p2d + ".repeatU", 16); cmds.setAttr(p2d + ".repeatV", 16)
    cmds.setAttr(chk + ".color1", 0.95, 0.95, 0.95, type="double3")
    cmds.setAttr(chk + ".color2", 0.08, 0.08, 0.08, type="double3")
    cmds.connectAttr(chk + ".outColor", mat + ".color")
    sg = cmds.sets(renderable=True, noSurfaceShader=True, empty=True, name="UVChecker_SG")
    cmds.connectAttr(mat + ".outColor", sg + ".surfaceShader")
    return sg

def record_materials(obj):
    shp = shape_of(obj)
    out = []
    for sg in set(cmds.listConnections(shp, type="shadingEngine") or []):
        mem = cmds.sets(sg, q=True) or []
        mine = [m for m in cmds.ls(mem, long=True) if m.split(".")[0].split("|")[1] == obj]
        if mine:
            out.append([sg, mine])
    return out

def main():
    os.makedirs(CAP, exist_ok=True)
    # back up the scene and existing snapshots first
    scene = cmds.file(q=True, sceneName=True)
    bak = scene.replace(".ma", "_preUnit6_backup.ma")
    if not os.path.exists(bak):
        shutil.copy2(scene, bak)
    oldsnap = IMG + "/old_snapshots"
    os.makedirs(oldsnap, exist_ok=True)
    for f in os.listdir(IMG):
        if f.lower().endswith(".png") and not os.path.exists(oldsnap + "/" + f):
            shutil.copy2(IMG + "/" + f, oldsnap + "/" + f)

    sg = checker_sg()
    mats = {}
    if os.path.exists(STATE):
        mats = json.load(open(STATE))

    # UV editor
    cmds.TextureViewWindow()
    uvp = cmds.getPanel(scriptType="polyTexturePlacementPanel")[0]

    for obj, label, unit in MODELS:
        try:
            L("---- %s (%s)" % (obj, label))
            # 2. freeze transforms + delete history
            cmds.makeIdentity(obj, apply=True, t=True, r=True, s=True, n=0, pn=True)
            cmds.delete(obj, constructionHistory=True)
            # 3. check UVs: overlaps / out of 0-1 -> repack
            ov = cmds.polyUVOverlap(obj + ".f[*]", oc=True) or []
            oor = out_of_range(obj)
            L("  overlapFaces=%d outOfRange=%s" % (len(ov), oor))
            if ov or oor:
                try:
                    cmds.u3dLayout(obj, res=1024, scl=1, spc=0.004, mar=0.004, box=[0, 1, 0, 1])
                    L("  repacked with u3dLayout")
                except Exception as e:
                    cmds.polyLayoutUV(obj + ".f[*]", l=2, sc=1, se=0, ps=0.4, rbf=1, fr=True)
                    L("  repacked with polyLayoutUV (%s)" % e)
                cmds.delete(obj, constructionHistory=True)
                ov2 = cmds.polyUVOverlap(obj + ".f[*]", oc=True) or []
                L("  after pack overlapFaces=%d outOfRange=%s" % (len(ov2), out_of_range(obj)))
                if ov2:
                    # folded / self-overlapping shells -> unfold every shell, then pack again
                    cmds.u3dUnfold(obj, ite=1, p=0, bi=1, tf=1, ms=1024, rs=0)
                    cmds.u3dLayout(obj, res=1024, scl=1, spc=0.004, mar=0.004, box=[0, 1, 0, 1])
                    cmds.delete(obj, constructionHistory=True)
                    ov3 = cmds.polyUVOverlap(obj + ".f[*]", oc=True) or []
                    L("  after unfold+pack overlapFaces=%d outOfRange=%s" % (len(ov3), out_of_range(obj)))
            # checker material (original assignment recorded for restore)
            if obj not in mats:
                mats[obj] = record_materials(obj)
            cmds.sets(obj, e=True, forceElement=sg)
            # UV snapshot 2048
            cmds.select(obj, r=True)
            snap = IMG + "/%s_UV.png" % label
            cmds.uvSnapshot(o=True, n=snap, xr=2048, yr=2048, ff="png", aa=True, r=255, g=255, b=255)
            L("  snapshot " + snap)
            # UV editor screenshot over checker
            cmds.select(obj, r=True)
            try:
                cmds.textureWindow(uvp, e=True, displayImage=True)
            except Exception: pass
            try:
                cmds.textureWindow(uvp, e=True, frameAll=True)
            except Exception as e:
                L("  frameAll failed: %s" % e)
            cmds.refresh(force=True)
            QtWidgets.QApplication.processEvents()
            grab_control(uvp, CAP + "/%s_%s_UVEditor.png" % (unit, label))
        except Exception:
            L(traceback.format_exc())

    json.dump(mats, open(STATE, "w"))
    cmds.select(clear=True)
    with open(LOG, "w") as f:
        f.write("\n".join(log))

main()
