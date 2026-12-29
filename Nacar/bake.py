import numpy as np
from PIL import Image,ImageDraw,ImageFilter
S=2048
base=np.array(Image.open('base.png'))
for f in ['alas','TIJERA']:
 d=dict(np.load(f+'.npz'));v,l,t,u,n=[d[k] for k in 'vltun']
 uv=u[t]*[S,-S]+[-.5,S-.5]
 tri=l[t]
 def indices(points,size):
  im=Image.new('I',(size,size));draw=ImageDraw.Draw(im)
  for j,p in enumerate(points.round().astype(int)):draw.polygon(list(map(tuple,p)),j+1)
  return np.array(im)
 idx=indices(uv,S)
 out=np.zeros((S,S,4),np.uint8)
 if f=='TIJERA':
  X,Y=(v[:,:2]-[-.235,-1.05]).T
  v[:,0]=.958*X-.287*Y;v[:,1]=.287*X+.958*Y
  mask=Image.fromarray((indices(v[tri,:2]*[210,-210]+[1024,900],S)>0).astype('uint8')*255)
  edge=1-np.array(mask.filter(ImageFilter.GaussianBlur(7)))/255
  n*=100
 def sat(x):return np.clip(x,0,1)
 for row in range(0,S,128):
  r,c=np.where(idx[row:row+128]);r+=row
  if not len(r):continue
  j=idx[r,c]-1
  a,b,h=uv[j].transpose(1,0,2);b-=a;h-=a
  def cross(p,q):return p[:,0]*q[:,1]-p[:,1]*q[:,0]
  delta=np.stack([c,r],1)-a
  det=cross(b,h);det[abs(det)<1e-10]=1
  s=sat(cross(delta,h)/det);q=sat(cross(b,delta)/det)
  w=np.stack([1-s-q,s,q],1)
  def interp(a):return np.einsum('ij,ijk->ki',w,a[tri[j]])
  x,y,z=interp(v)
  if f=='alas':
   top=tri[j,0]<6
   k=np.where(top,(x-1.46)/4.26,(y-.34)/6.3)
   B=np.where(top,330-170*k+(y+.51+1.49*k)*228,730+(x-1.72)*360)
   A=15+1508*k
   col=base[B.clip(0,1023).astype(int),A.clip(0,1535).astype(int)].copy()
   col[:,3]=255*sat((col[:,3].astype(float)-25)/205)*((k>=-.009)&(k<=1.007)&(abs(B-np.where(top,250,740))<228))
   out[r,c]=col
  else:
   nx,ny,nz=interp(n)
   e=edge[(900-210*y).astype(int),(1024+210*x).astype(int)]
   gl=sat(e*2.35)**2
   wave=np.sin(27*y+12*x+np.sin(x*33+y*45))*.5+np.sin(y*90-21*x)*.17+np.sin(6*y+4*x)
   lite=sat(.35+.38*nx+.25*ny+.14*wave+.18*np.sin(10*x+4*y))
   blade=sat((-y-.14)*7)
   red=sat(.1+.48*blade+.48*np.abs(nx)+gl+.1*wave)
   def rgb(k,col):return k[:,None]*col
   color=[16,11,24]+rgb(lite,[54,56,69])+rgb(red**2,[106,0,10])+rgb(gl,[72,27,22])+rgb(blade,[42,-9,-8])
   emission=(gl*.76+.18*abs(nx)+.06)*(blade+.09)*(1+.22*wave)+.6*np.exp(-70*(x*x+y*y))
   out[r,c,:3]=color.clip(0,255);out[r,c,3]=255*sat(emission)
 if f=='alas':Image.fromarray(out).save('Alas_RGBA.png')
 else:
  for i in range(6):
   for axis in [0,1]:
    for step in [-1,1]:
     valid=(idx==0)&(np.roll(idx,step,axis)>0)
     out[valid]=np.roll(out,step,axis)[valid];idx[valid]=1
  Image.fromarray(out[:,:,:3]).save('Obsidiana.png')
  Image.fromarray(out[:,:,3]).save('Carmesi.png')
