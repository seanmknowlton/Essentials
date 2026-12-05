import math
def vp3(obj, name, k=4.0):
    panel = [p for p in cmds.getPanel(visiblePanels=True) if cmds.getPanel(typeOf=p) == "modelPanel"][0]
    origcam = cmds.modelPanel(panel, q=True, camera=True)
    bb = cmds.exactWorldBoundingBox(obj)
    c = [(bb[0]+bb[3])/2, (bb[1]+bb[4])/2, (bb[2]+bb[5])/2]
    r = 0.5*math.sqrt((bb[3]-bb[0])**2+(bb[4]-bb[1])**2+(bb[5]-bb[2])**2)
    m = cmds.xform("persp", q=True, ws=True, matrix=True)
    z = [m[8], m[9], m[10]]
    zl = math.sqrt(sum(a*a for a in z)); z = [a/zl for a in z]
    d = r * k
    cam = cmds.camera(name="capCam")[0]
    cmds.setAttr(cam + ".rotate", *cmds.xform("persp", q=True, ws=True, rotation=True))
    cmds.setAttr(cam + ".translate", c[0]+z[0]*d, c[1]+z[1]*d, c[2]+z[2]*d)
    cmds.setAttr(cam + ".nearClipPlane", max(0.01, d*0.05))
    cmds.lookThru(panel, cam)
    cmds.select(clear=True)
    cmds.modelEditor(panel, e=True, displayTextures=True, displayAppearance="smoothShaded", grid=False, hud=False)
    path = CAP + "/%s_Viewport.png" % name
    cmds.playblast(frame=[cmds.currentTime(q=True)], format="image", compression="png", completeFilename=path,
                   viewer=False, showOrnaments=False, widthHeight=(1600, 1000), percent=100,
                   forceOverwrite=True, editorPanelName=panel)
    cmds.lookThru(panel, origcam)
    cmds.delete(cam)
    cmds.modelEditor(panel, e=True, grid=True, hud=True)
K = {"Fireplace":3.0,"Sofa":2.8,"Pillow":5.0,"Small_Coffe_Table":4.0,"Candle":9.0,
     "TV":3.5,"Remote":7.0,"Pot":5.0,"Planter":6.0,"Aloe":5.0}
for o, l, u in SET:
    vp3(o, "%s_%s" % (u, l), K[o])
