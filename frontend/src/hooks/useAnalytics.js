import { useEffect, useState } from "react";
import { getReadingHistory } from "../services/gardens";

export default function useAnalytics(siteId, plotId) {
  const [rows, setRows] = useState(null);
  const [error, setError] = useState("");
  const [attempt, setAttempt] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    let timer;
    async function load() {
      try {
        // Chỉ đọc các mẫu đã lưu của bồn được chọn. Analytics không sinh thêm mẫu.
        const data = await getReadingHistory(siteId, plotId, controller.signal);
        if (!controller.signal.aborted) { setRows(data); setError(""); }
      } catch (e) {
        if (!controller.signal.aborted) setError(e.message);
      } finally {
        if (!controller.signal.aborted) timer = setTimeout(load, 10000);
      }
    }
    load();
    return () => { controller.abort(); clearTimeout(timer); };
  }, [siteId, plotId, attempt]);
  return { rows, error, retry: () => setAttempt(n => n + 1) };
}
