"""OBS simulado em localhost. Todo o estado de gravação fica em memória."""
import asyncio
import base64
import hashlib
import json
from pathlib import Path
import subprocess

from websockets.asyncio.server import serve
from websockets.exceptions import ConnectionClosed

calls = []
cases = ["trocar", "repetir", "fonte extra", "oculta", "outro app",
         "estúdio", "live", "câmera", "gravando"]
seen = []


def digest(s):
    return base64.b64encode(hashlib.sha256(s.encode()).digest()).decode()


async def serve_test(ws):
    async def send(op, **data):
        await ws.send(json.dumps(dict(op=op, d=data)))

    await send(0, rpcVersion=1, mock=True, authentication=dict(salt="test-salt", challenge="test-challenge"))
    auth = json.loads(await ws.recv())
    assert auth["op"] == 1
    assert auth["d"]["authentication"] == digest(digest("example-test-onlytest-salt") + "test-challenge")
    await send(2, negotiatedRpcVersion=1)
    active, scene, case = False, "Outra", None
    while True:
        try:
            packet = json.loads(await ws.recv())
        except ConnectionClosed:
            return
        assert packet["op"] == 6
        req = packet["d"]
        name = req["requestType"]
        calls.append(name)
        data = {}
        if name == "StartRecord":
            assert case is None
            active = True
        elif name == "StopRecord":
            assert case is None
            active = False
            data = dict(outputPath="C:/Videos/gravacao-teste.mkv")
        elif name == "GetRecordStatus":
            data = dict(outputActive=active or case == "gravando")
        elif name == "GetSceneItemList":
            assert req["requestData"] == {"sceneName": "ChatGPT"}
            case = cases[len(seen)]
            seen.append(case)
            if case != "repetir":
                scene = "Outra"
            data = dict(sceneItems=[
                dict(sourceName="Meu monitor 2", sceneItemEnabled=case != "oculta"),
                dict(sourceName="Monitor", sceneItemEnabled=case == "fonte extra")])
        elif name == "GetInputSettings":
            assert req["requestData"] == {"inputName": "Meu monitor 2"}
            target = "app.exe" if case == "outro app" else "brave.exe"
            data = dict(inputKind="window_capture" if case=="outro app" else "monitor_capture", inputSettings={"window": "Título:Classe:" + target})
        elif name == "GetStudioModeEnabled":
            data = dict(studioModeEnabled=case == "estúdio")
        elif name == "GetCurrentProgramScene":
            data = dict(currentProgramSceneName=scene)
        elif name == "GetStreamStatus":
            data = dict(outputActive=case == "live")
        elif name == "GetVirtualCamStatus":
            data = dict(outputActive=case == "câmera")
        elif name == "SetCurrentProgramScene":
            assert case == "trocar"
            assert req["requestData"] == {"sceneName": "ChatGPT"}
            scene = "ChatGPT"
        else:
            raise AssertionError(name)
        await send(7, requestType=name, requestId=req["requestId"],
                   requestStatus=dict(result=True, code=100), responseData=data)


async def run():
    exe = Path(__file__).resolve().parents[1] / "JARVIS7.exe"
    async with serve(serve_test, "127.0.0.1", 54671, subprotocols=["obswebsocket.json"]):
        result = await asyncio.to_thread(subprocess.run, [str(exe), "--test-obs"], cwd=exe.parent, timeout=25)
        assert result.returncode == 0 and seen == cases, (result.returncode, seen)
        assert calls.count("StartRecord") == 1 and calls.count("StopRecord") == 1
        assert calls.count("SetCurrentProgramScene") == 1
        print("OK", len(calls), "requisições simuladas.", seen)


if __name__ == "__main__":
    asyncio.run(run())
