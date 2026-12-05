import maya.cmds as cmds, json
STATE = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/scripts/uv_unit6_materials.json"
LOGF = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/scripts/uv_final_log.txt"
out = []
mats = json.load(open(STATE))
for obj, recs in mats.items():
    for sg, mem in recs:
        mem = [m for m in mem if cmds.objExists(m)]
        if mem and cmds.objExists(sg):
            cmds.sets(mem, e=True, forceElement=sg)
    out.append("restored %s -> %s" % (obj, [r[0] for r in recs]))
for rn in cmds.ls(type="reference"):
    if rn == "sharedReferenceNode" or rn.startswith("_UNKNOWN"):
        continue
    try:
        f = cmds.referenceQuery(rn, filename=True)
        cmds.file(f, loadReference=rn)
        out.append("reloaded %s (%s)" % (rn, f))
    except Exception as e:
        out.append("ref %s: %s" % (rn, e))
for o in ["Fireplace","Sofa","Pillow","Small_Coffe_Table","Candle","TV","Remote","Pot","Planter","Aloe"]:
    hist = [h for h in (cmds.listHistory(o, pruneDagObjects=True) or []) if cmds.nodeType(h) not in ("groupId","shadingEngine")]
    m = cmds.xform(o, q=True, matrix=True)
    out.append("%s history=%d identity=%s" % (o, len(hist), all(abs(a-b)<1e-4 for a,b in zip(m,[1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1]))))
cmds.file(save=True, type="mayaAscii")
out.append("saved " + cmds.file(q=True, sceneName=True))
open(LOGF, "w").write("\n".join(out))
