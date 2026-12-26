import base64,hashlib,json,asyncio,subprocess
from websockets.asyncio.server import serve
def digest(s):
    return base64.b64encode(hashlib.sha256(s.encode()).digest()).decode()
calls=[]
async def serve_test(ws):
    async def send(op,**data):await ws.send(json.dumps(dict(op=op,d=data)))
    await send(0,rpcVersion=1,mock=True,authentication=dict(salt="test-salt",challenge="test-challenge"))
    auth=json.loads(await ws.recv())
    assert auth["op"]==1 and auth["d"]["authentication"]==digest(digest('example-test-onlytest-salt')+'test-challenge')
    await send(2,negotiatedRpcVersion=1)
    active=False
    for i in range(8):
        packet=json.loads(await ws.recv())
        assert packet['op']==6
        req=packet['d']
        name=req['requestType']
        calls.append(name)
        if name=='StartRecord':active=True
        if name=='StopRecord':active=False
        await send(7,requestType=name,requestId=req['requestId'],requestStatus=dict(result=True,code=100),responseData=dict(outputActive=active))
async def run():
    async with serve(serve_test,'127.0.0.1',54671,subprotocols=['obswebsocket.json']):
        result=await asyncio.to_thread(subprocess.run,['.\\Atalhos.exe','--test-obs'],timeout=25)
        print(result.returncode,calls)
        assert result.returncode==0 and calls.count('StartRecord')==1 and calls.count('StopRecord')==1
asyncio.run(run())
