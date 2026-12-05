import maya.cmds as cmds, traceback, json
LOGF = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/scripts/uv_fix2_log.txt"
STATE = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/scripts/uv_unit6_materials.json"
IMG = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/images"
out = []
def ovl(o):
    return len(cmds.polyUVOverlap(o + ".f[*]", oc=True) or [])
def relayout(o, seams=False):
    if seams:
        cmds.u3dAutoSeam(o, s=0, p=1)
    cmds.u3dUnfold(o, ite=2, p=0, bi=1, tf=1, ms=1024, rs=0)
    cmds.u3dLayout(o, res=2048, scl=1, spc=0.012, mar=0.012, box=[0, 1, 0, 1])
    cmds.delete(o, constructionHistory=True)
mats = json.load(open(STATE))
for o, seams in (("Fireplace", False), ("Planter", False), ("Side_Table", False), ("Aloe", False)):
    try:
        if o not in mats:
            cmds.makeIdentity(o, apply=True, t=True, r=True, s=True, n=0, pn=True)
            cmds.delete(o, constructionHistory=True)
            shp = cmds.listRelatives(o, shapes=True, fullPath=True)[0]
            rec = []
            for sg in set(cmds.listConnections(shp, type="shadingEngine") or []):
                mem = [m for m in cmds.ls(cmds.sets(sg, q=True) or [], long=True) if m.split(".")[0].split("|")[1] == o]
                if mem: rec.append([sg, mem])
            mats[o] = rec
        before = ovl(o)
        relayout(o, seams)
        out.append("%s overlapFaces before=%d after=%d" % (o, before, ovl(o)))
        cmds.sets(o, e=True, forceElement="UVChecker_SG")
        cmds.select(o, r=True)
        lab = {"Side_Table": "SideTable"}.get(o, o)
        cmds.uvSnapshot(o=True, n=IMG + "/%s_UV.png" % lab, xr=2048, yr=2048, ff="png", aa=True, r=255, g=255, b=255)
    except Exception:
        out.append(o + " ERROR\n" + traceback.format_exc())
json.dump(mats, open(STATE, "w"))
open(LOGF, "w").write("\n".join(out))
