import { useEffect, useState } from "react";
import { getReadingHistory } from "../services/gardens";
import { gardenMetrics } from "../data/gardenMap";

const time = ms => new Date(ms).toLocaleTimeString();

export default function PlotHistory({ siteId, plot, sampledAt }) {
  const [metricKey, setMetricKey] = useState("moisture");
  const [samples, setSamples] = useState(null);
  const [error, setError] = useState(false);
  const [retry, setRetry] = useState(0);
  useEffect(() => {
    // Lấy mẫu theo ID bồn đang chọn. Khi đổi bồn, hủy yêu cầu cũ để tránh hiển thị nhầm.
    const controller = new AbortController();
    getReadingHistory(siteId, plot.id, controller.signal).then(rows => {
      if (!controller.signal.aborted) { setSamples(rows); setError(false); }
    }).catch(() => { if (!controller.signal.aborted) setError(true); });
    return () => controller.abort();
  }, [siteId, plot.id, sampledAt, retry]);

  const metric = gardenMetrics.find(item => item.key === metricKey);
  const rows = samples || [];
  const values = rows.map(row => row.reading[metricKey]);
  const low = Math.min(...values), high = Math.max(...values);
  const start = rows[0]?.sampledAt, end = rows.at(-1)?.sampledAt;
  // Trục X dùng thời điểm đo thực tế, nên khoảng nghỉ lấy mẫu sẽ rộng hơn.
  // Trục Y co theo min/max của chỉ số đã chọn. Nếu mọi giá trị bằng nhau, vẽ ở giữa.
  const points = rows.map((row, i) => ({
    x: start === end ? 300 : 8 + 584 * (row.sampledAt - start) / (end - start),
    y: low === high ? 64 : 118 - 108 * (values[i] - low) / (high - low),
  }));
  const last = points.at(-1);
  return <section className="garden-plot-info history-panel">
    <div className="garden-plot-info-heading"><h4>Simulated history · {plot.name}</h4>
      <select aria-label="Chart metric" value={metricKey} onChange={e => setMetricKey(e.target.value)}>
        {gardenMetrics.map(m => <option key={m.key} value={m.key}>{m.label} ({m.unit})</option>)}
      </select>
    </div>
    {error && <p role="alert">Could not load history. <button onClick={() => setRetry(n => n + 1)}>Retry</button></p>}
    {last ? <>
      <p>{rows.length} samples · {low.toFixed(2)}–{high.toFixed(2)} {metric.unit}</p>
      <svg viewBox="0 0 600 128" width="100%" height="150" role="img" aria-label={`${metric.label} over time for ${plot.name}`}>
        <path d="M8 10H592 M8 64H592 M8 118H592" fill="none" stroke="#dae6de"/>
        <polyline points={points.map(p => `${p.x},${p.y}`).join(" ")} fill="none" stroke="#347d57" strokeWidth="2.5"/>
        <circle cx={last.x} cy={last.y} r="4" fill="#347d57"/>
      </svg>
      <div className="history-times"><time>{time(start)}</time><time>{time(end)}</time></div>
    </> : !error && <p>{samples ? "No samples recorded yet." : "Loading history…"}</p>}
  </section>;
}
