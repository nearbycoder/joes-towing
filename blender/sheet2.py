import sys
from PIL import Image
# sheet2.py out.png cols width files...
out,cols,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); fs=sys.argv[4:]
ims=[Image.open(f).convert('RGB') for f in fs]; ims=[i.resize((w,int(i.height*w/i.width))) for i in ims]; h=max(i.height for i in ims); rows=(len(ims)+cols-1)//cols
s=Image.new('RGB',(w*cols,h*rows)); [s.paste(i,((k%cols)*w,(k//cols)*h)) for k,i in enumerate(ims)]; s.save(out)
