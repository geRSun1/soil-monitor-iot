import { getSimulatedReadings } from "../services/gardens";
import { useEffect, useState } from "react";

const randomBetween = (min, max) => min + Math.random() * (max - min);
const clamp = (value, min, max) => Math.min(max, Math.max(min, value));

// Vườn mẫu chưa có siteId dùng số ngẫu nhiên trong trình duyệt. Vườn đã lưu lấy mẫu từ backend.
function createReading() {
  return {
    ph: randomBetween(5.8, 7.2),
    moisture: randomBetween(38, 68),
    ec: randomBetween(0.55, 1.45),
    nitrogen: randomBetween(75, 145),
    phosphorus: randomBetween(25, 65),
    potassium: randomBetween(100, 210),
  };
}

function drift(value, amount, min, max) {
  return clamp(value + randomBetween(-amount, amount), min, max);
}

export function getPlotHealth(reading) {
  // Điểm minh họa đạt 100 tại độ ẩm 52% và pH 6,5. Trọng số lần lượt là 60% và 40%.
  const moistureScore = Math.max(0, 100 - Math.abs(reading.moisture - 52) * 2.2);
  const phScore = Math.max(0, 100 - Math.abs(reading.ph - 6.5) * 32);
  const score = Math.round(moistureScore * 0.6 + phScore * 0.4);
  return { score, tone: score >= 78 ? "strong" : score >= 58 ? "healthy" : "attention" };
}

export default function useSimulatedReadings(plots, running, siteId) {
  const plotKey = plots.map((plot) => plot.id).join("|");
  const [readings, setReadings] = useState({});
  const [lastUpdated, setLastUpdated] = useState(() => new Date());

  useEffect(() => {
    if (siteId) return;
    setReadings((current) => {
      const next = {};
      plots.forEach((plot) => { next[plot.id] = current[plot.id] || createReading(); });
      return next;
    });
  }, [plotKey, siteId]);

  useEffect(() => {
    if (siteId) return;
    if (!running || !plots.length) return undefined;
    const timer = window.setInterval(() => {
      setReadings((current) => {
        const next = { ...current };
        plots.forEach((plot) => {
          const value = current[plot.id] || createReading();
          next[plot.id] = {
            ph: drift(value.ph, 0.08, 5.2, 8.2),
            moisture: drift(value.moisture, 1.8, 18, 85),
            ec: drift(value.ec, 0.06, 0.1, 3),
            nitrogen: drift(value.nitrogen, 3, 10, 250),
            phosphorus: drift(value.phosphorus, 1.5, 5, 150),
            potassium: drift(value.potassium, 4, 20, 350),
          };
        });
        return next;
      });
      setLastUpdated(new Date());
    }, 4000);
    return () => window.clearInterval(timer);
  }, [plotKey, running, siteId]);

  const [snapshot, setSnapshot] = useState(null);
  const [failure, setFailure] = useState(null);
  useEffect(() => {
    if (!siteId || !running) return;
    const controller = new AbortController();
    let timer;
    // Mỗi lần gọi lấy mẫu cho cả vườn. Đợi phản hồi rồi mới hẹn lần tiếp theo để tránh chồng yêu cầu.
    async function refresh() {
      try {
        const result = await getSimulatedReadings(siteId, controller.signal);
        if (!controller.signal.aborted) {
          setSnapshot({ ...result, siteId });
          setFailure(null);
        }
      } catch {
        if (!controller.signal.aborted) setFailure(siteId);
      } finally {
        if (!controller.signal.aborted) timer = window.setTimeout(refresh, 4000);
      }
    }
    refresh();
    return () => {
      controller.abort();
      window.clearTimeout(timer);
    };
  }, [siteId, running]);

  if (!siteId) return { readings, lastUpdated };
  const current = snapshot?.siteId === siteId ? snapshot : null;
  return {
    readings: current?.readings || {},
    lastUpdated: current ? new Date(current.sampledAt) : null,
    failed: failure === siteId,
  };
}

