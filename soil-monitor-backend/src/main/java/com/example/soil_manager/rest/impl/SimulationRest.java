package com.example.soil_manager.rest.impl;

import com.example.soil_manager.model.farm.dto.PlotResponse;
import com.example.soil_manager.model.farm.service.FarmService;
import org.springframework.web.bind.annotation.*;
import org.springframework.jdbc.core.JdbcTemplate;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.http.HttpStatus;
import org.springframework.web.server.ResponseStatusException;
import java.time.Instant;
import java.util.*;

@RestController
@RequestMapping("/api/sites")
public class SimulationRest {
    private final FarmService farms;

    private final JdbcTemplate db;

    public SimulationRest(FarmService farms, JdbcTemplate db) {
        this.db = db;
        this.farms = farms;
    }

    public record Reading(double ph, double moisture, double ec, int nitrogen, int phosphorus, int potassium) {}
    public record Snapshot(long sampledAt, Map<UUID, Reading> readings) {}

    @GetMapping("/{siteId}/simulated-readings")
    @Transactional
    public Snapshot readings(@PathVariable UUID siteId) {
        // Chia thời gian thành từng khoảng 4 giây. Các tab gọi trong cùng khoảng sẽ dùng chung tick.
        long tick = Instant.now().getEpochSecond() / 4;
        Map<UUID, Reading> readings = new LinkedHashMap<>();
        for (PlotResponse plot : farms.getPlots(siteId)) {
            Reading value = sample(plot, tick);
            // Khóa (plot_id, sampled_at) chỉ cho phép một mẫu mỗi bồn trong một tick.
            db.update("""
                    INSERT INTO farm.simulated_readings
                    (plot_id, sampled_at, ph, moisture, ec, nitrogen, phosphorus, potassium)
                    VALUES (?, ?, ?, ?, ?, ?, ?, ?) ON CONFLICT (plot_id, sampled_at) DO NOTHING
                    """, plot.plotId(), tick * 4000, value.ph(), value.moisture(), value.ec(),
                    value.nitrogen(), value.phosphorus(), value.potassium());
            readings.put(plot.plotId(), value);
        }
        return new Snapshot(tick * 4000, readings);
    }

    public record Sample(long sampledAt, Reading reading) {}

    @GetMapping("/{siteId}/plots/{plotId}/simulated-history")
    @Transactional(readOnly = true)
    public List<Sample> history(@PathVariable UUID siteId, @PathVariable UUID plotId) {
        if (farms.getPlots(siteId).stream().noneMatch(plot -> plot.plotId().equals(plotId))) {
            throw new ResponseStatusException(HttpStatus.NOT_FOUND, "Plot not found");
        }
        List<Sample> samples = db.query("""
                SELECT sampled_at, ph, moisture, ec, nitrogen, phosphorus, potassium
                FROM farm.simulated_readings WHERE plot_id = ?
                ORDER BY sampled_at DESC LIMIT 120
                """, (row, index) -> new Sample(row.getLong("sampled_at"),
                new Reading(row.getDouble("ph"), row.getDouble("moisture"), row.getDouble("ec"),
                        row.getInt("nitrogen"), row.getInt("phosphorus"), row.getInt("potassium"))), plotId);
        // SQL lấy 120 mẫu mới nhất. Đảo thứ tự để biểu đồ chạy từ cũ đến mới.
        Collections.reverse(samples);
        return samples;
    }

    private Reading sample(PlotResponse plot, long tick) {
        // ID bồn, tên cây và loại đất tạo seed cố định. Với cùng cấu hình và tick,
        // hàm luôn trả cùng kết quả. Các hệ số bên dưới là giả định cho bản mô phỏng.
        Random profile = new Random(Objects.hash(plot.plotId(), plot.cropName(), plot.soilType()));
        double phase = profile.nextDouble() * 2 * Math.PI;
        // Hai sóng sin chạy từ -1 đến 1. Chia tick cho 65 làm dinh dưỡng đổi chậm hơn độ ẩm (chia 15).
        double waterCycle = Math.sin(tick / 15.0 + phase);
        double nutrientCycle = Math.sin(tick / 65.0 + phase);
        // Độ ẩm dao động ±8 điểm phần trăm quanh mức nền của bồn. EC giảm khi độ ẩm tăng.
        double moisture = 40 + profile.nextDouble() * 25 + 8 * waterCycle;
        double ph = 5.9 + profile.nextDouble() + 0.2 * nutrientCycle;
        double ec = 0.7 + profile.nextDouble() * 0.7 - 0.12 * waterCycle;
        return new Reading(ph, moisture, ec,
                (int)Math.round(85 + profile.nextDouble() * 55 + 6 * nutrientCycle),
                (int)Math.round(30 + profile.nextDouble() * 25 + 3 * nutrientCycle),
                (int)Math.round(120 + profile.nextDouble() * 80 + 8 * nutrientCycle));
    }
}

