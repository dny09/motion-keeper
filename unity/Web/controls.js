// Optional WebGL inputs. Pose estimation runs locally, only after explicit selection.
(() => {
  let stream, detector, video, token = 0, state = 0, anchor, sample, sampleTime;
  const body = [0, -1];
  function stop() {
    ++token;
    stream?.getTracks().forEach(track => track.stop());
    detector?.close();
    video?.remove();
    video = detector = stream = anchor = null;
    body[0] = state = 0;
    body[1] = -1;
  }
  function track(id) {
    if (id !== token) return;
    try {
      const now = performance.now();
      if (video.currentTime !== sampleTime && video.readyState >= 2) {
        sampleTime = video.currentTime;
        sample = detector.detectForVideo(video, now).landmarks[0];
        body[0] = 0;
        body[1] = -1;
        if (!sample || [11,12,15,16,23,24].some(n => sample[n].visibility < .55)) {
          state = 2;
        } else {
          const x = (sample[11].x + sample[12].x) / 2;
          const y = (sample[11].y + sample[12].y) / 2;
          const span = Math.max(.07, Math.abs(sample[11].x - sample[12].x));
          if (!anchor) anchor = {x, span};
          state = 3;
          const offset = (anchor.x - x) / anchor.span;
          body[0] = Math.abs(offset) < .16 ? 0 : Math.max(-1,Math.min(1,offset));
          const hands = [sample[15],sample[16]];
          const wrist = hands.sort((a,b) => Math.abs(b.x-x)-Math.abs(a.x-x))[0];
          if (Math.abs(wrist.x-x) > .95 * span) {
            const row = wrist.y < y-.15*span ? 0 : wrist.y > y+.65*span ? 2 : 1;
            body[1] = row*3+(wrist.x<x ? 2 : 0);
          } else if (hands.every(p => p.y<y-.2*span)) body[1]=1;
          else if (hands.every(p => Math.abs(p.x-x)<.45*span && p.y<y+.75*span)) body[1]=4;
        }
      }
      requestAnimationFrame(() => track(id));
    } catch { stop(); state=-1; }
  }
  async function start() {
    stop();
    const id=token;
    state=1;
    try {
      const camera=await navigator.mediaDevices.getUserMedia({video:{facingMode:'user',width:640,height:480},audio:false});
      if (id!==token) { camera.getTracks().forEach(t=>t.stop()); return; }
      stream=camera;
      camera.getVideoTracks()[0].onended=()=>{ if(id===token)stop(); };
      video=document.createElement('video');
      video.muted=true;
      video.playsInline=true;
      video.srcObject=camera;
      await video.play();
      const base='https://cdn.jsdelivr.net/npm/@mediapipe/tasks-vision@0.10.21';
      const {FilesetResolver,PoseLandmarker}=await import(base+'/vision_bundle.mjs');
      const files=await FilesetResolver.forVisionTasks(base+'/wasm');
      if (id!==token) return;
      const model=await PoseLandmarker.createFromOptions(files,{
        baseOptions:{modelAssetPath:'https://storage.googleapis.com/mediapipe-models/pose_landmarker/pose_landmarker_lite/float16/1/pose_landmarker_lite.task'},
        runningMode:'VIDEO',numPoses:1
      });
      if(id!==token){model.close();return;}
      detector=model;
      state=2;
      track(id);
    } catch { if(id===token){stop();state=-1;} }
  }
  let pad;
  window.mkInput=(index)=>{
    if(index===30){start();return 0;}
    if(index===31){stop();return 0;}
    if(index===32)return state;
    if(index===33)return body[0];
    if(index===34)return body[1];
    if(index >= 40 && index < 46) {
      try {
        const records=JSON.parse(localStorage.getItem('gk-desvio-v1') || '{}');
        const key=(index>=43 ? 'free-' : '')+['rookie','pro','elite'][(index-40)%3];
        return Math.min(18,Math.max(0,Number(records[key])||0));
      } catch { return 0; }
    }
    if(index===0){
      try { pad=Array.from(navigator.getGamepads?.() || []).find(Boolean); }
      catch { pad=null; }
      return pad?1:0;
    }
    if(!pad)return 0;
    return index<=4 ? (pad.axes[index-1]||0) : (pad.buttons[index-5]?.value||0);
  };
  window.addEventListener('pagehide',stop);
})();
