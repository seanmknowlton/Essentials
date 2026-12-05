import maya.cmds as cmds
for o in ("Fireplace", "Planter", "Side_Table"):
    cmds.u3dUnfold(o, ite=2, p=0, bi=1, tf=1, ms=1024, rs=0)
    cmds.u3dLayout(o, res=2048, scl=1, spc=0.01, mar=0.01, box=[0, 1, 0, 1])
    cmds.delete(o, constructionHistory=True)
    print(o, len(cmds.polyUVOverlap(o + ".f[*]", oc=True) or []))
cmds.setAttr("UVChecker_FILE.fileTextureName", r"C:/GitHub/Essentials/DAGV1100and1200/Maya/sourceimages/UVChecker_dark.png", type="string")
