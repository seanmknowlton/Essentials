out=[]
for o in ["Pillow","Candle","Candle2:Candle","Pillow1:Pillow","Sofa","Remote"]:
    try:
        out.append("%s %s vis=%s ls=%s" % (o, [round(x,2) for x in cmds.exactWorldBoundingBox(o)], cmds.getAttr(o+".visibility"), cmds.ls(o, long=True)))
    except Exception as e:
        out.append("%s ERR %s" % (o, e))
open(r"C:/GitHub/Essentials/DAGV1100and1200/Maya/scripts/bb.txt","w").write("\n".join(out))
