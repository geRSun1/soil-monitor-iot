import { useCallback, useEffect, useRef, useState } from "react";
import Icon from "./Icon";

function QrCamera({ onCode, onError }) {
  const videoRef = useRef(null);

  useEffect(() => {
    let stream;
    let timer;
    let cancelled = false;

    async function start() {
      if (!("BarcodeDetector" in window)) {
        onError("This browser cannot scan QR codes directly. Enter the device code below.");
        return;
      }
      if (!navigator.mediaDevices?.getUserMedia) {
        onError("Camera access is unavailable. Use HTTPS or enter the device code manually.");
        return;
      }
      try {
        const detector = new window.BarcodeDetector({ formats: ["qr_code"] });
        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "environment" } });
        if (cancelled) { stream.getTracks().forEach((track) => track.stop()); return; }
        videoRef.current.srcObject = stream;
        await videoRef.current.play();
        timer = window.setInterval(async () => {
          if (cancelled || !videoRef.current || videoRef.current.readyState < 2) return;
          try {
            const codes = await detector.detect(videoRef.current);
            if (codes[0]?.rawValue) onCode(codes[0].rawValue);
          } catch { /* Keep scanning while the camera produces a readable frame. */ }
        }, 350);
      } catch {
        onError("Could not open the camera. Check camera permissions or enter the device code manually.");
      }
    }

    start();
    return () => {
      cancelled = true;
      window.clearInterval(timer);
      stream?.getTracks().forEach((track) => track.stop());
    };
  }, [onCode, onError]);

  return <video className="device-qr-video" ref={videoRef} muted playsInline aria-label="Camera quét mã QR" />;
}

function codeFromQr(value) {
  const raw = value.trim();
  try {
    const url = new URL(raw);
    return url.searchParams.get("deviceCode") || url.searchParams.get("code") || raw;
  } catch {
    return raw;
  }
}

export default function DeviceAssignmentDialog({ plot, onClose, onAssign, saving, error }) {
  const [deviceCode, setDeviceCode] = useState("");
  const [scanning, setScanning] = useState(false);
  const [scanError, setScanError] = useState("");

  const acceptCode = useCallback((value) => {
    setDeviceCode(codeFromQr(value));
    setScanning(false);
    setScanError("");
  }, []);
  const setCameraError = useCallback((message) => setScanError(message), []);

  function submit(event) {
    event.preventDefault();
    const cleaned = deviceCode.trim();
    if (cleaned) onAssign(cleaned);
  }

  return (
    <div className="modal-backdrop device-dialog-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget && !saving) onClose(); }}>
      <form className="garden-form device-assignment-dialog" onSubmit={submit} aria-labelledby="device-dialog-title">
        <button className="modal-close" type="button" onClick={onClose} aria-label="Close" disabled={saving}>×</button>
        <span className="device-dialog-icon"><Icon name="radio" size={19} /></span>
        <h2 id="device-dialog-title">Assign a device</h2>
        <p>Plot <strong>{plot.name}</strong> · Enter the code printed on the device or scan its QR code.</p>

        {scanning && <QrCamera onCode={acceptCode} onError={setCameraError} />}
        {scanError && <p className="device-dialog-hint" role="status">{scanError}</p>}

        <label htmlFor="device-code">Device code</label>
        <div className="device-code-row">
          <input id="device-code" autoFocus autoComplete="off" value={deviceCode} onChange={(event) => setDeviceCode(event.target.value)} placeholder="e.g. SM-042" required />
          <button type="button" className="device-scan-button" onClick={() => { setScanError(""); setScanning((value) => !value); }}>
            <Icon name="radio" size={15} /> {scanning ? "Stop camera" : "Scan QR"}
          </button>
        </div>
        {error && <p className="garden-api-error" role="alert">{error}</p>}
        <p className="device-dialog-footnote"><Icon name="info" size={14} /> The device must already be registered in your workspace.</p>
        <div className="device-dialog-actions">
          <button type="button" className="lab-secondary-button" onClick={onClose} disabled={saving}>Cancel</button>
          <button type="submit" className="login-submit" disabled={saving || !deviceCode.trim()}>{saving ? "Assigning…" : "Assign device"}</button>
        </div>
      </form>
    </div>
  );
}
