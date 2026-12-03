package com.example.soil_manager.model.farm.entity;

import jakarta.persistence.*;
import java.io.Serializable;
import java.util.UUID;
import org.hibernate.annotations.OnDelete;
import org.hibernate.annotations.OnDeleteAction;

@Entity
@Table(name = "simulated_readings", schema = "farm")
@IdClass(SimulatedReading.Key.class)
public class SimulatedReading {
    public record Key(UUID plotId, long sampledAt) implements Serializable {}

    @Id @Column(name = "plot_id") private UUID plotId;
    @Id @Column(name = "sampled_at") private long sampledAt;
    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "plot_id", insertable = false, updatable = false)
    @OnDelete(action = OnDeleteAction.CASCADE)
    private Plot plot;

    @Column(nullable = false) private double ph;
    @Column(nullable = false) private double moisture;
    @Column(nullable = false) private double ec;
    @Column(nullable = false) private int nitrogen;
    @Column(nullable = false) private int phosphorus;
    @Column(nullable = false) private int potassium;
}
