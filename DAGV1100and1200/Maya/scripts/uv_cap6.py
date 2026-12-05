import maya.cmds as cmds
import maya.OpenMayaUI as omui
import time
try:
    from PySide6 import QtWidgets, QtGui
    from shiboken6 import wrapInstance
except ImportError:
    from PySide2 import QtWidgets, QtGui
    from shiboken2 import wrapInstance

CAP = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/images/Unit6"

def uvpanel():
    cmds.TextureViewWindow()
    return cmds.getPanel(scriptType="polyTexturePlacementPanel")[0]

def show(obj):
    p = uvpanel()
    cmds.select(obj, r=True)
    try:
        ptr = omui.MQtUtil.findControl(p)
        win = wrapInstance(int(ptr), QtWidgets.QWidget).window()
        win.showNormal(); win.resize(1800, 1150); win.move(230, 60)
    except Exception as e:
        print("resize fail", e)
    for kw in (dict(displayCheckered=False), dict(displayImage=False), dict(displayImage=True),
               dict(displayStyle="color")):
        try:
            cmds.textureWindow(p, e=True, **kw)
        except Exception as e:
            print("flag fail", kw, e)
    try:
        cmds.textureWindow(p, e=True, frameAll=True)
    except Exception as e:
        print("frame fail", e)
    cmds.refresh(force=True)
    return p

def grab(p, path):
    ptr = omui.MQtUtil.findControl(p)
    w = wrapInstance(int(ptr), QtWidgets.QWidget)
    for _ in range(5):
        QtWidgets.QApplication.processEvents(); cmds.refresh(force=True); time.sleep(0.1)
    tl = w.mapToGlobal(w.rect().topLeft())
    scr = QtGui.QGuiApplication.screenAt(tl) or QtGui.QGuiApplication.primaryScreen()
    g = scr.geometry()
    pix = scr.grabWindow(0, tl.x() - g.x(), tl.y() - g.y(), w.width(), w.height())
    pix.save(path, "PNG")

def cap(obj, label, unit):
    p = show(obj)
    grab(p, CAP + "/%s_%s_UVEditor.png" % (unit, label))

def use_file_checker():
    path = r"C:/GitHub/Essentials/DAGV1100and1200/Maya/sourceimages/UVChecker.png"
    if not cmds.objExists("UVChecker_FILE"):
        fn = cmds.shadingNode("file", asTexture=True, isColorManaged=True, name="UVChecker_FILE")
        p2 = cmds.shadingNode("place2dTexture", asUtility=True, name="UVChecker_FILE_place2d")
        for a in ("coverage","translateFrame","rotateFrame","mirrorU","mirrorV","stagger","wrapU","wrapV",
                  "repeatUV","offset","rotateUV","noiseUV","vertexUvOne","vertexUvTwo","vertexUvThree",
                  "vertexCameraOne"):
            cmds.connectAttr(p2 + "." + a, fn + "." + a, f=True)
        cmds.connectAttr(p2 + ".outUV", fn + ".uv", f=True)
        cmds.connectAttr(p2 + ".outUvFilterSize", fn + ".uvFilterSize", f=True)
        cmds.setAttr(fn + ".fileTextureName", path, type="string")
    cmds.connectAttr("UVChecker_FILE.outColor", "UVChecker_MAT.color", f=True)


MODELS = [("Fireplace","Fireplace","6A"),("Sofa","Couch","6A"),("Pillow","Pillow","6A"),
          ("Small_Coffe_Table","SmallTable","6A"),("Candle","Candle","6A"),("TV","TV","6B"),
          ("Remote","Remote","6B"),("Pot","Pot","6B"),("Planter","Planter","6B"),("Side_Table","SideTable","6B")]

def capall(models=None):
    for o, l, u in (models or MODELS):
        cap(o, l, u)
    cmds.select(clear=True)


def g(label, unit):
    p = cmds.getPanel(scriptType="polyTexturePlacementPanel")[0]
    grab(p, CAP + "/%s_%s_UVEditor.png" % (unit, label))
