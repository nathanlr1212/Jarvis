import struct,math,zlib
def chunk(t,b):
    return struct.pack(">I",len(b))+t+b+struct.pack(">I",zlib.crc32(t+b))
def draw(x,y):
    r=math.hypot(x,y)
    if r>.99:return bytes(4)
    a=math.atan2(y,x)
    if .72<r<.79 and abs(math.cos(a*3+.5))>.16 or .47<r<.51 or r<.29:
        return bytes([77,235,213,255])
    return bytes([10,24,42,255])
def png(n):
    raw=b''.join(b'\0'+b''.join(draw((2*x+1)/n-1,(2*y+1)/n-1) for x in range(n)) for y in range(n))
    return b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',n,n,8,6,0,0,0))+chunk(b'IDAT',zlib.compress(raw))+chunk(b'IEND',b'')
sizes=[16,24,32,48,64,128,256]
h=struct.pack('<HHH',0,1,len(sizes))
body=b''
for n in sizes:
    p=png(n)
    h+=struct.pack('<BBBBHHII',n%256,n%256,0,0,1,32,len(p),6+16*len(sizes)+len(body))
    body+=p
open("Jarvis.ico","wb").write(h+body)
