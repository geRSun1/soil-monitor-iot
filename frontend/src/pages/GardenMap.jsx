import PlotHistory from "../components/PlotHistory";
import { useEffect, useRef, useState } from "react";
import GardenBeds, { cropSymbol } from "../components/GardenBeds";
import Icon from "../components/Icon";
import DeviceAssignmentDialog from "../components/DeviceAssignmentDialog";
import { Intro, PageFooter } from "../components/Shared";
import { gardenMetrics } from "../data/gardenMap";
import useGardenMap from "../hooks/useGardenMap";
import useSimulatedReadings, { getPlotHealth } from "../hooks/useSimulatedReadings";
import { assignDeviceToPlot, unassignDeviceFromPlot } from "../services/devices";

export default function GardenMap() {
  const { garden, plots, selected, setSelected, updatePlot } = useGardenMap();
  const [simulationRunning, setSimulationRunning] = useState(true);
  const { readings, lastUpdated, failed } = useSimulatedReadings(plots, simulationRunning, garden?.id);
  const selectedReading = readings[selected.id];
  const columns = garden?.columns || Math.max(1, ...plots.map((plot) => (plot.columnIndex ?? 0) + 1));
  const rows = garden?.rows || Math.max(1, ...plots.map((plot) => (plot.rowIndex ?? 0) + 1));
  const [spaceDown, setSpaceDown] = useState(false);
  const [dragging, setDragging] = useState(false);
  const [pan, setPan] = useState({ x: 0, y: 0 });
  const [deviceDialogOpen, setDeviceDialogOpen] = useState(false);
  const [deviceSaving, setDeviceSaving] = useState(false);
  const [deviceError, setDeviceError] = useState("");
  const spaceRef = useRef(false);
  const dragRef = useRef(null);
  const didDragRef = useRef(false);

  useEffect(() => {
    const keyDown = (event) => {
      if (event.code === "Space" && !["INPUT", "TEXTAREA", "SELECT"].includes(event.target.tagName)) {
        event.preventDefault();
        spaceRef.current = true;
        setSpaceDown(true);
      }
    };
    const keyUp = (event) => {
      if (event.code === "Space") { spaceRef.current = false; setSpaceDown(false); }
    };
    const blur = () => { spaceRef.current = false; setSpaceDown(false); setDragging(false); dragRef.current = null; };
    window.addEventListener("keydown", keyDown);
    window.addEventListener("keyup", keyUp);
    window.addEventListener("blur", blur);
    return () => { window.removeEventListener("keydown", keyDown); window.removeEventListener("keyup", keyUp); window.removeEventListener("blur", blur); };
  }, []);

  function startPan(event) {
    if (!spaceRef.current || event.button !== 0) return;
    event.preventDefault();
    event.currentTarget.setPointerCapture(event.pointerId);
    dragRef.current = { pointerId: event.pointerId, x: event.clientX, y: event.clientY, panX: pan.x, panY: pan.y };
    didDragRef.current = false;
    setDragging(true);
  }

  function movePan(event) {
    const drag = dragRef.current;
    if (!drag || drag.pointerId !== event.pointerId) return;
    const dx = event.clientX - drag.x;
    const dy = event.clientY - drag.y;
    if (Math.abs(dx) + Math.abs(dy) > 3) didDragRef.current = true;
    setPan({ x: drag.panX + dx, y: drag.panY + dy });
  }

  function endPan(event) {
    if (!dragRef.current) return;
    if (event.currentTarget.hasPointerCapture(event.pointerId)) event.currentTarget.releasePointerCapture(event.pointerId);
    dragRef.current = null;
    setDragging(false);
  }

  async function assignDevice(deviceCode) {
    setDeviceSaving(true);
    setDeviceError("");
    try {
      const result = await assignDeviceToPlot(selected.id, deviceCode);
      const device = result?.device || result;
      updatePlot(selected.id, {
        device,
        deviceId: device?.deviceId || device?.id,
        deviceCode: device?.deviceCode || deviceCode,
        deviceName: device?.name || device?.deviceName || deviceCode,
      });
      setDeviceDialogOpen(false);
    } catch (error) {
      setDeviceError(error.message || "Could not assign the device to this plot.");
    } finally {
      setDeviceSaving(false);
    }
  }

  async function unassignDevice() {
    const deviceId = selected.deviceId || selected.device?.deviceId || selected.device?.id;
    if (!deviceId) return;
    setDeviceSaving(true);
    setDeviceError("");
    try {
      await unassignDeviceFromPlot(selected.id, deviceId);
      updatePlot(selected.id, { device: null, deviceId: null, deviceCode: null, deviceName: null });
    } catch (error) {
      setDeviceError(error.message || "Could not unassign the device from this plot.");
    } finally {
      setDeviceSaving(false);
    }
  }

  return (
    <>
      <Intro title={garden?.name || "Your garden, bed by bed."} subtitle={`${garden?.area ? `${garden.area} m² · ` : ""}${garden?.plantCount ?? plots.length} plants · Select a bed to see its soil readings.`} right="Simulated sensor data" />
      <section className="panel garden-panel garden-page-panel" aria-labelledby="garden-map-title">
        <div className="garden-header">
          <div>
            <div className="garden-eyebrow"><Icon name="sprout" size={14} /> YOUR GROWING SPACE</div>
            <h3 id="garden-map-title">Garden map</h3>
            <p>{plots.length} planting slots · {rows} × {columns} layout</p>
          </div>
          <button type="button" className={`garden-live simulation-toggle ${simulationRunning ? "" : "simulation-paused"}`} onClick={() => setSimulationRunning((running) => !running)} aria-pressed={simulationRunning}>
            <i /> {simulationRunning ? "Simulation live · Pause" : "Simulation paused · Resume"}
          </button>
        </div>
        <div className="garden-content">
          <div className={`garden-scene ${spaceDown ? "pan-ready" : ""} ${dragging ? "is-panning" : ""}`} aria-label={`Garden layout with ${plots.length} soil plots`} onPointerDown={startPan} onPointerMove={movePan} onPointerUp={endPan} onPointerCancel={endPan}>
            <div className="garden-compass"><span>N</span><b>↑</b></div>
            <GardenBeds plots={plots} columns={columns} selected={selected} readings={readings}
              health={getPlotHealth} pan={pan} onSelect={plot => {
                if (didDragRef.current) { didDragRef.current = false; return; }
                setSelected(plot);
              }} />
            <div className="garden-scene-caption"><span>GARDEN LAYOUT</span><span>{rows} ROWS · {columns} COLUMNS</span></div>
          </div>
          <div className="garden-details garden-reading-details">
            <div className="selected-bed-heading">
              <div><span>SELECTED SLOT {selected.displayId || selected.id}</span><h4>{selected.name}</h4><p>{selected.crop} · {selected.soilType || "Soil not set"}</p></div>
              <span className="selected-bed-mark" aria-hidden="true">{cropSymbol(selected.crop)}</span>
            </div>
            <div className={`reading-status ${simulationRunning ? "reading-live" : "reading-paused"}`}><i /> {!simulationRunning ? "Simulation paused" : failed ? "Cannot load readings · retrying" : "Demo simulation · every 4 seconds"}{lastUpdated && ` · Last update ${lastUpdated.toLocaleTimeString()}`}</div>
            <div className="soil-metric-grid">
              {gardenMetrics.map((metric) => (
                <article className="soil-metric-card" key={metric.key}>
                  <div><span className="soil-metric-icon"><Icon name={metric.icon} size={16} /></span><span>{metric.label}</span></div>
                  <strong>{selectedReading ? (metric.key === "ph" || metric.key === "ec" ? selectedReading[metric.key].toFixed(1) : Math.round(selectedReading[metric.key])) : "—"}<small>{metric.unit}</small></strong>
                  <p>{metric.note}</p>
                </article>
              ))}
            </div>
            <p className="reading-footnote"><Icon name="info" size={14} /> Simulated demo values only; no physical sensor is connected.</p>
          </div>
        </div>
        {garden?.id && <PlotHistory key={selected.id} siteId={garden.id} plot={selected} sampledAt={lastUpdated?.getTime()} />}
        <section className="garden-plot-info" aria-live="polite" aria-label="Selected plot information">
          <div className="garden-plot-info-heading">
            <div><span className="garden-eyebrow"><Icon name="grid" size={14} /> SELECTED PLOT</span><h4>{selected.name}</h4></div>
            <div className="garden-device-actions">
              {selected.deviceName || selected.device?.name || selected.deviceCode ? <button type="button" className="garden-device-link-button" disabled={deviceSaving || !selected.deviceId && !selected.device?.deviceId && !selected.device?.id} onClick={unassignDevice}>Unassign device</button> : <button type="button" className="garden-device-link-button" disabled={!garden?.id || !selected.id || !/^[\da-f-]{36}$/i.test(selected.id)} onClick={() => { setDeviceError(""); setDeviceDialogOpen(true); }}>+ Assign device</button>}
              <span className="garden-plot-info-id">Plot {selected.displayId || selected.id}</span>
            </div>
          </div>
          <div className="garden-plot-info-grid">
            <article className="garden-plot-info-item"><span><Icon name="sprout" size={16} />Plant name</span><strong>{selected.cropName || selected.crop || "Not specified"}</strong></article>
            <article className="garden-plot-info-item"><span><Icon name="radio" size={16} />Device name</span><strong>{selected.deviceName || selected.device?.name || "No device assigned"}</strong></article>
            <article className="garden-plot-info-item"><span><Icon name="leaf" size={16} />Soil type</span><strong>{selected.soilType || "Not specified"}</strong></article>
          </div>
          {deviceError && !deviceDialogOpen && <p className="garden-api-error" role="alert">{deviceError}</p>}
        </section>
      </section>
      {deviceDialogOpen && <DeviceAssignmentDialog plot={selected} onClose={() => setDeviceDialogOpen(false)} onAssign={assignDevice} saving={deviceSaving} error={deviceError} />}
      <PageFooter />
    </>
  );
}


