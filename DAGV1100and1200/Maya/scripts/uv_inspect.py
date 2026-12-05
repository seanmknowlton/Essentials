import maya.cmds as cmds
import maya.api.OpenMaya as om
import math, os

OUT = r"C:\GitHub\Essentials\DAGV1100and1200\Maya\scripts\uv_report.txt"

def mesh_stats(shape):
    sel = om.MSelectionList(); sel.add(shape)
    dag = sel.getDagPath(0)
    fn = om.MFnMesh(dag)
    nuv = fn.numUVs()
    if nuv == 0:
        return dict(faces=fn.numPolygons, uvs=0, shells=0, out=0, nouv=fn.numPolygons, cv=-1, ratio=0)
    nshell, _ = fn.getUvShellsIds()
    us, vs = fn.getUVs()
    out = sum(1 for u, v in zip(us, vs) if u < -0.001 or u > 1.001 or v < -0.001 or v > 1.001)
    it = om.MItMeshPolygon(dag)
    ratios = []; nouv = 0; wsum = 0; usum = 0
    while not it.isDone():
        if not it.hasUVs():
            nouv += 1
        else:
            wa = it.getArea(om.MSpace.kWorld)
            ua = it.getUVArea()
            if wa > 1e-9:
                ratios.append((ua / wa, wa))
                wsum += wa; usum += ua
        it.next()
    cv = -1
    if ratios and wsum > 0:
        mean = usum / wsum
        if mean > 0:
            var = sum(w * (r - mean) ** 2 for r, w in ratios) / wsum
            cv = math.sqrt(var) / mean
    return dict(faces=fn.numPolygons, uvs=nuv, shells=nshell, out=out, nouv=nouv, cv=cv, ratio=usum)

lines = []
tops = cmds.ls(assemblies=True, long=True)
for t in tops:
    if cmds.listRelatives(t, shapes=True, type="camera"):
        continue
    shapes = cmds.listRelatives(t, allDescendents=True, type="mesh", fullPath=True) or []
    shapes = [s for s in shapes if not cmds.getAttr(s + ".intermediateObject")]
    if not shapes:
        continue
    lines.append("== %s  (%d meshes)" % (t, len(shapes)))
    for s in shapes:
        xf = cmds.listRelatives(s, parent=True, fullPath=True)[0]
        hist = [h for h in (cmds.listHistory(s, pruneDagObjects=True) or []) if cmds.nodeType(h) not in ("groupId", "shadingEngine")]
        m = cmds.xform(xf, q=True, matrix=True, worldSpace=False)
        ident = all(abs(a - b) < 1e-4 for a, b in zip(m, [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1]))
        try:
            st = mesh_stats(s)
        except Exception as e:
            lines.append("   %s ERR %s" % (xf, e)); continue
        sgs = cmds.listConnections(s, type="shadingEngine") or []
        lines.append("   %-60s f=%d shells=%d outUV=%d noUVface=%d stretchCV=%.2f uvArea=%.3f hist=%d frozen=%s sg=%s" % (
            xf, st["faces"], st["shells"], st["out"], st["nouv"], st["cv"], st["ratio"], len(hist), ident, ",".join(set(sgs))))

with open(OUT, "w") as f:
    f.write("\n".join(lines))
print("UV report written: " + OUT)
