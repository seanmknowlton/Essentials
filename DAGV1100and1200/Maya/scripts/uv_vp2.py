FITS = {"Fireplace":0.55,"Sofa":0.6,"Pillow":0.3,"Small_Coffe_Table":0.45,"Candle":0.2,
        "TV":0.4,"Remote":0.2,"Pot":0.3,"Planter":0.25,"Aloe":0.25}
def vpall2():
    for o, l, u in SET:
        vp(o, "%s_%s" % (u, l), fit=FITS[o])
vpall2()
