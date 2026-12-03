const crops = [
  [/carrot|ca rot/, "🥕"], [/tomato|ca chua/, "🍅"],
  [/lettuce|leafy greens|xa lach|rau diep/, "🥬"], [/herb|rau thom|hung que/, "🌿"],
  [/pepper|\bot\b/, "🌶️"], [/bean|dau que|dau co ve/, "🫘"],
  [/strawberr|dau tay/, "🍓"], [/squash|bi do|bi ngo/, "🎃"],
];

const soils = [
  [/sand|cat/, "#c99f62", 4, 0.9], [/clay|set/, "#ac644e", 13, 2],
  [/silt|phu sa|dat bun/, "#918574", 6, 1], [/peat|than bun/, "#514137", 9, 2.4],
  [/chalk|voi/, "#bab6a2", 8, 2.1], [/potting|hon hop|gia the/, "#654836", 7, 1.8],
  [/loam|dat thit/, "#886247", 8, 1.3],
];

function normalize(value) {
  return (value || "").toLowerCase().normalize("NFD").replace(/\p{M}/gu, "").replaceAll("đ", "d");
}

export function cropSymbol(crop) {
  return crops.find(([pattern]) => pattern.test(normalize(crop)))?.[1] || "🌱";
}

export default function GardenBeds({ plots, columns, selected, readings, health, onSelect, pan }) {
  const beds = plots.map((plot, index) => {
    const row = plot.rowIndex ?? Math.floor(index / columns);
    const col = plot.columnIndex ?? index % columns;
    return { plot, index, x: (col - row) * 56, y: (col + row) * 33 };
  }).sort((a, b) => a.y - b.y);
  if (!beds.length) return null;
  const xs = beds.map(b => b.x), ys = beds.map(b => b.y);
  const left = Math.min(...xs) - 57, top = Math.min(...ys) - 48;
  const width = Math.max(112, Math.max(...xs) + 57 - left);
  const height = Math.max(96, Math.max(...ys) + 44 - top);

  return <div className="bed-viewport" style={{ transform: `translate(${pan.x}px, ${pan.y}px)` }}>
    <svg viewBox={[left, top, width, height].join(" ")} className="bed-map" aria-label="Garden beds">
      {beds.map(({plot, index, x, y}) => {
        const [, color, spacing, grain] = soils.find(([p]) => p.test(normalize(plot.soilType))) || [null, "#805e49", 10, 1.4];
        const active = plot.id === selected.id;
        const label = `${plot.name} · ${plot.crop} · ${plot.soilType || "Soil not set"}`;
        const score = readings[plot.id] && health(readings[plot.id]).score;
        return <g key={plot.id} transform={`translate(${x} ${y})`} role="button" tabIndex={0}
          className="illustrated-bed" aria-label={label} aria-pressed={active} onClick={() => onSelect(plot)}
          onKeyDown={event => { if (["Enter", " "].includes(event.key)) { event.preventDefault(); event.stopPropagation(); onSelect(plot); } }}>
          <title>{label}</title>
          <defs><pattern id={`soil-grain-${index}`} width={spacing} height={spacing} patternUnits="userSpaceOnUse">
            <circle cx="2" cy="2" r={grain} fill="#fff1d4" opacity=".42"/>
            <path d={`M0 ${spacing-1} l3 -1`} stroke="#372417" opacity=".35"/>
          </pattern></defs>
          <path d="M-51 0 L0 28 L51 0 V8 L0 37 L-51 8Z" fill="#705139"/>
          <path d="M0 28 L51 0 V8 L0 37Z" fill="#503b2c"/>
          <path className="bed-rim" d="M-51 0 L0 -28 L51 0 L0 28Z" fill={color} stroke={active ? "#41b57b" : "#d5c29f"} strokeWidth={active ? 4 : 2}/>
          <path d="M-48 0 L0 -26 L48 0 L0 26Z" fill={`url(#soil-grain-${index})`}/>
          <text textAnchor="middle" y="5" fontSize="33" aria-hidden="true">{cropSymbol(plot.crop)}</text>
          <text x="-23" y="5" textAnchor="middle" className="bed-value">{plot.displayId}</text>
          <text x="23" y="5" textAnchor="middle" className="bed-value">{score ?? "–"}</text>
        </g>;
      })}
    </svg>
  </div>;
}
