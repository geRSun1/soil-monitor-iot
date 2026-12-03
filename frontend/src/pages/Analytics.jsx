import { useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import { FilterChip, Intro, PageFooter } from "../components/Shared";
import { analyticsCharts } from "../data/analytics";
import useAnalytics from "../hooks/useAnalytics";
import { getGarden } from "../services/gardens";

const format = n => n.toLocaleString(undefined, { maximumFractionDigits: 2 });
const timestamp = ms => new Date(ms).toLocaleString();

function HistoryChart({ chart, rows, bed }) {
  const { title, unit, series } = chart;
  const first = rows[0], last = rows.at(-1);
  const values = rows.flatMap(row => series.map(([key]) => row.reading[key]));
  const low = Math.min(...values), high = Math.max(...values);
  // Tọa độ X theo thời gian thực. Ba đường N/P/K dùng chung thang mg/kg.
  const x = ms => first === last ? 212 : 52 + 330 * (ms - first.sampledAt) / (last.sampledAt - first.sampledAt);
  const y = n => low === high ? 71 : 128 - 114 * (n - low) / (high - low);
  return <section className="panel analytics-chart-card">
    <h3>{title} <small>({unit})</small></h3>
    <svg viewBox="0 0 400 145" width="100%" role="img" aria-label={title + " over time for " + bed}>
      {(low === high ? [low] : [high, (high + low) / 2, low]).map(n => <g key={n}>
        <text x="44" y={y(n) + 4} textAnchor="end" fontSize="11" fill="#566e62">{format(n)}</text>
        <path d={`M52 ${y(n)}H382`} stroke="#dce7df"/>
      </g>)}
      {series.map(([key, label, color]) => <g key={key}><title>{label}</title>
        <polyline points={rows.map(r => [x(r.sampledAt), y(r.reading[key])].join(",")).join(" ")} fill="none" stroke={color} strokeWidth="2.5"/>
        <circle cx={x(last.sampledAt)} cy={y(last.reading[key])} r="3" fill={color}/>
      </g>)}
    </svg>
    <div className="history-times"><time>{timestamp(first.sampledAt)}</time><time>{timestamp(last.sampledAt)}</time></div>
    <p>{series.map(([key,label,color]) => <strong key={key} style={{color, marginRight:14}}>{label} {format(last.reading[key])} {unit}</strong>)}</p>
  </section>;
}

function BedHistory({ siteId, bed }) {
  const { rows, error, retry } = useAnalytics(siteId, bed.id);
  const [visible, setVisible] = useState(analyticsCharts.map(chart => chart.title));
  return <>
    {error && <p role="alert">Could not refresh history. {error} <button onClick={retry}>Retry</button></p>}
    {rows?.length ? <>
      <div className="analytics-toolbar"><span>{bed.name} · {rows.length} saved samples</span><div className="parameter-filters">
        {analyticsCharts.map(({title}) => <FilterChip key={title} active={visible.includes(title)} onClick={() => setVisible(list => list.includes(title) ? list.filter(item => item !== title) : [...list,title])}>{title}</FilterChip>)}
      </div></div>
      <div className="analytics-grid">{analyticsCharts.filter(c => visible.includes(c.title)).map(c => <HistoryChart key={c.title} chart={c} rows={rows} bed={bed.name}/>)}</div>
    </> : !error && <p>{rows ? "No saved samples for this bed yet. Run the simulation on Garden Map to record readings." : "Loading saved samples…"}</p>}
  </>;
}

function GardenAnalytics({ siteId }) {
  const [garden, setGarden] = useState(null);
  const [selected, setSelected] = useState("");
  const [error, setError] = useState("");
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    let active = true;
    getGarden(siteId).then(data => {
      if (active) { setGarden(data); setError(""); setSelected(data.beds[0]?.id || ""); }
    }).catch(e => { if (active) setError(e.message); });
    return () => { active = false; };
  }, [siteId, attempt]);
  const bed = garden?.beds.find(item => item.id === selected);
  return <>
    <Intro title="Soil analytics" subtitle={garden?.name || "Garden readings"} right="Latest 120 saved samples"/>
    {error ? <p role="alert">{error} <button onClick={() => setAttempt(n => n + 1)}>Retry</button></p>
      : !garden ? <p>Loading garden…</p> : !bed ? <p>This garden has no beds.</p> : <>
        <label className="history-panel">Garden bed <select value={selected} onChange={e => setSelected(e.target.value)}>
          {garden.beds.map(b => <option key={b.id} value={b.id}>{b.name}{b.crop && " · " + b.crop}</option>)}
        </select></label>
        <BedHistory key={selected} siteId={siteId} bed={bed}/>
      </>}
    <PageFooter/>
  </>;
}

export default function Analytics() {
  const { gardenId } = useParams();
  return gardenId ? <GardenAnalytics key={gardenId} siteId={gardenId}/> : <Link to="/overview">Choose a garden to view analytics</Link>;
}
