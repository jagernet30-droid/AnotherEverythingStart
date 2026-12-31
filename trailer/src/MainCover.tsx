import React from "react";
import { AbsoluteFill } from "remotion";

const FONT = "'Segoe UI Variable Display', 'Segoe UI', system-ui, -apple-system, sans-serif";

export const MainCover: React.FC = () => {
  const pinned = [
    { name: "Explorer", color: "#F5B841", icon: "📁" },
    { name: "Edge", color: "#0078D4", icon: "🌐" },
    { name: "Store", color: "#16A34A", icon: "🛍" },
    { name: "Settings", color: "#64748B", icon: "⚙" },
    { name: "Photos", color: "#38BDF8", icon: "🖼" },
    { name: "Terminal", color: "#334155", icon: ">_" },
    { name: "Spotify", color: "#1DB954", icon: "♫" },
    { name: "Calc", color: "#475569", icon: "±" },
  ];

  return (
    <AbsoluteFill
      style={{
        background: "radial-gradient(circle at 72% 45%, #231438 0%, #0D0916 62%, #06050B 100%)",
        fontFamily: FONT,
        overflow: "hidden",
        display: "flex",
        flexDirection: "row",
        alignItems: "center",
        padding: "0 92px",
        gap: 64,
      }}
    >
      {/* Ambient glow */}
      <div
        style={{
          position: "absolute",
          width: 920,
          height: 920,
          borderRadius: "50%",
          right: -40,
          top: -120,
          background: "radial-gradient(circle, rgba(138, 43, 226, 0.28) 0%, transparent 68%)",
          filter: "blur(60px)",
        }}
      />
      <div
        style={{
          position: "absolute",
          width: 780,
          height: 780,
          borderRadius: "50%",
          left: -140,
          bottom: -220,
          background: "radial-gradient(circle, rgba(0, 145, 255, 0.22) 0%, transparent 68%)",
          filter: "blur(70px)",
        }}
      />
      <div
        style={{
          position: "absolute",
          inset: 0,
          backgroundImage:
            "linear-gradient(rgba(255,255,255,0.024) 1px, transparent 1px), linear-gradient(90deg, rgba(255,255,255,0.024) 1px, transparent 1px)",
          backgroundSize: "64px 64px",
        }}
      />

      {/* LEFT: Main Hook & Value Prop */}
      <div style={{ width: 740, zIndex: 2, display: "flex", flexDirection: "column" }}>
        <div style={{ display: "flex", alignItems: "center", gap: 14, marginBottom: 26 }}>
          <div
            style={{
              width: 52,
              height: 52,
              borderRadius: 13,
              background: "linear-gradient(135deg, #0078D4 0%, #60CDFF 100%)",
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              boxShadow: "0 10px 28px rgba(0,120,212,0.5)",
            }}
          >
            <svg width="28" height="28" viewBox="0 0 64 64" fill="none">
              <circle cx="27" cy="27" r="15" stroke="white" strokeWidth="6.5" />
              <line x1="38.5" y1="38.5" x2="52" y2="52" stroke="white" strokeWidth="6.5" strokeLinecap="round" />
            </svg>
          </div>
          <span style={{ fontSize: 26, fontWeight: 700, color: "white", letterSpacing: -0.5 }}>
            AnotherEverythingStart
          </span>
          <span
            style={{
              padding: "5px 14px",
              borderRadius: 999,
              background: "rgba(52, 211, 153, 0.16)",
              border: "1px solid rgba(52, 211, 153, 0.36)",
              color: "#6EE7B7",
              fontSize: 15,
              fontWeight: 700,
              marginLeft: 4,
            }}
          >
            FREE • MIT
          </span>
        </div>

        <div
          style={{
            fontSize: 74,
            fontWeight: 800,
            letterSpacing: -2.4,
            lineHeight: 1.06,
            color: "white",
          }}
        >
          1:1 Windows 11 Start.
        </div>
        <div
          style={{
            fontSize: 70,
            fontWeight: 800,
            letterSpacing: -2.2,
            lineHeight: 1.08,
            background: "linear-gradient(90deg, #60CDFF 0%, #C084FC 100%)",
            WebkitBackgroundClip: "text",
            WebkitTextFillColor: "transparent",
            marginTop: 4,
          }}
        >
          Powered by Everything.
        </div>

        <div
          style={{
            fontSize: 29,
            color: "rgba(255,255,255,0.82)",
            marginTop: 26,
            lineHeight: 1.38,
            fontWeight: 450,
          }}
        >
          No separate retro window. No extra floating launcher.
          <br />
          <span style={{ color: "#FFA6B6", fontWeight: 650 }}>No paying $7 for Start11</span> just to look native.
        </div>

        <div style={{ display: "flex", flexDirection: "column", gap: 14, marginTop: 34 }}>
          {[
            "Hijacks Win, Win+S, & taskbar Search cleanly (zero flash)",
            "<1ms Everything files + Windows Settings + Microsoft Store apps",
            "Real frosted Acrylic • Multi-monitor • Zero Explorer DLL injection",
          ].map((point) => (
            <div key={point} style={{ display: "flex", alignItems: "center", gap: 12, fontSize: 21, color: "#E6F4FF" }}>
              <span
                style={{
                  width: 24,
                  height: 24,
                  borderRadius: "50%",
                  background: "rgba(96, 205, 255, 0.2)",
                  color: "#60CDFF",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  fontSize: 14,
                  fontWeight: 800,
                }}
              >
                ✓
              </span>
              <span>{point}</span>
            </div>
          ))}
        </div>
      </div>

      {/* RIGHT: Crisp 1:1 Windows 11 Start + Search + Taskbar Visual */}
      <div
        style={{
          flex: 1,
          zIndex: 2,
          display: "flex",
          flexDirection: "column",
          alignItems: "center",
          gap: 16,
          perspective: 1400,
        }}
      >
        <div
          style={{
            width: 860,
            borderRadius: 16,
            background: "rgba(42, 34, 54, 0.84)",
            border: "1px solid rgba(255,255,255,0.20)",
            boxShadow: "0 40px 100px rgba(0,0,0,0.65), 0 0 0 1px rgba(255,255,255,0.06)",
            overflow: "hidden",
            color: "white",
            transform: "rotateY(-5deg) rotateX(2deg)",
          }}
        >
          {/* Search pill */}
          <div style={{ padding: "22px 26px 14px" }}>
            <div
              style={{
                height: 44,
                borderRadius: 22,
                background: "rgba(12, 10, 20, 0.62)",
                border: "1px solid rgba(96, 205, 255, 0.38)",
                display: "flex",
                alignItems: "center",
                justifyContent: "space-between",
                padding: "0 18px",
              }}
            >
              <div style={{ display: "flex", alignItems: "center", gap: 12 }}>
                <span style={{ color: "#60CDFF", fontSize: 18 }}>🔍</span>
                <span style={{ fontSize: 17, fontWeight: 500 }}>
                  resume
                  <span
                    style={{
                      display: "inline-block",
                      width: 2,
                      height: 19,
                      background: "#60CDFF",
                      marginLeft: 2,
                      verticalAlign: "middle",
                    }}
                  />
                </span>
              </div>
              <span
                style={{
                  padding: "4px 11px",
                  borderRadius: 999,
                  background: "rgba(52, 211, 153, 0.18)",
                  color: "#6EE7B7",
                  fontSize: 12.5,
                  fontWeight: 700,
                }}
              >
                0.4 ms • Everything
              </span>
            </div>
          </div>

          {/* Compact Pinned strip + Live Search split */}
          <div style={{ padding: "0 26px 18px", display: "flex", gap: 16 }}>
            {/* Results */}
            <div style={{ flex: 1, display: "flex", flexDirection: "column", gap: 9 }}>
              <div style={{ fontSize: 12, fontWeight: 650, color: "rgba(255,255,255,0.65)" }}>Best match</div>
              <div
                style={{
                  padding: "13px 14px",
                  borderRadius: 10,
                  background: "rgba(96, 205, 255, 0.15)",
                  border: "1px solid rgba(96, 205, 255, 0.34)",
                  display: "flex",
                  alignItems: "center",
                  gap: 12,
                }}
              >
                <div style={{ width: 3.5, height: 26, borderRadius: 2, background: "#60CDFF" }} />
                <div
                  style={{
                    width: 40,
                    height: 40,
                    borderRadius: 8,
                    background: "#EF4444",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    fontSize: 13,
                    fontWeight: 800,
                  }}
                >
                  PDF
                </div>
                <div style={{ flex: 1 }}>
                  <div style={{ fontSize: 16, fontWeight: 700 }}>Resume_2026.pdf</div>
                  <div style={{ fontSize: 12, color: "rgba(255,255,255,0.7)" }}>C:\Users\Alex\Documents\Career</div>
                </div>
                <span style={{ fontSize: 12, color: "#6EE7B7", fontWeight: 600 }}>1-click</span>
              </div>

              <div style={{ fontSize: 12, fontWeight: 650, color: "rgba(255,255,255,0.58)", marginTop: 4 }}>
                Apps, Settings &amp; Files
              </div>
              {[
                { name: "Bluetooth & devices", sub: "System settings", badge: "Settings", color: "#0078D4", icon: "ᛒ" },
                { name: "Spotify", sub: "Microsoft Store App", badge: "App", color: "#1DB954", icon: "♫" },
                { name: "Resume_Portfolio", sub: "C:\\Users\\Alex\\Projects", badge: "Folder", color: "#F5B841", icon: "📁" },
                { name: "View advanced system settings", sub: "Control panel", badge: "Settings", color: "#0284C7", icon: "⚙" },
              ].map((m) => (
                <div
                  key={m.name}
                  style={{
                    padding: "9px 12px",
                    borderRadius: 8,
                    background: "rgba(255,255,255,0.08)",
                    display: "flex",
                    alignItems: "center",
                    gap: 12,
                  }}
                >
                  <div
                    style={{
                      width: 30,
                      height: 30,
                      borderRadius: 6,
                      background: m.color,
                      display: "flex",
                      alignItems: "center",
                      justifyContent: "center",
                      fontSize: 14,
                      fontWeight: 700,
                    }}
                  >
                    {m.icon}
                  </div>
                  <div style={{ flex: 1 }}>
                    <div style={{ fontSize: 14, fontWeight: 600 }}>{m.name}</div>
                    <div style={{ fontSize: 11.5, color: "rgba(255,255,255,0.6)" }}>{m.sub}</div>
                  </div>
                  <span style={{ fontSize: 11.5, color: "rgba(255,255,255,0.55)" }}>{m.badge}</span>
                </div>
              ))}
            </div>

            {/* Preview Pane */}
            <div
              style={{
                width: 245,
                borderRadius: 10,
                background: "rgba(255,255,255,0.08)",
                border: "1px solid rgba(255,255,255,0.12)",
                padding: 16,
                display: "flex",
                flexDirection: "column",
                alignItems: "center",
              }}
            >
              <div
                style={{
                  width: 58,
                  height: 58,
                  borderRadius: 12,
                  background: "#EF4444",
                  display: "flex",
                  alignItems: "center",
                  justifyContent: "center",
                  fontSize: 20,
                  fontWeight: 800,
                  marginTop: 8,
                  marginBottom: 12,
                }}
              >
                PDF
              </div>
              <div style={{ fontSize: 15, fontWeight: 700, textAlign: "center" }}>Resume_2026.pdf</div>
              <div style={{ fontSize: 11.5, color: "rgba(255,255,255,0.6)", marginTop: 4 }}>248 KB • Today</div>
              <div style={{ width: "100%", height: 1, background: "rgba(255,255,255,0.14)", margin: "14px 0 10px" }} />
              {["↗  Open", "📁  Open file location", "📋  Copy full path", "🛡  Run as administrator"].map((a) => (
                <div key={a} style={{ width: "100%", padding: "7px 8px", fontSize: 12.5, color: "rgba(255,255,255,0.9)" }}>
                  {a}
                </div>
              ))}
            </div>
          </div>

          {/* 1:1 Pinned Strip Preview + Footer */}
          <div
            style={{
              padding: "12px 26px",
              borderTop: "1px solid rgba(255,255,255,0.1)",
              background: "rgba(0,0,0,0.22)",
              display: "flex",
              alignItems: "center",
              justifyContent: "space-between",
            }}
          >
            <div style={{ display: "flex", gap: 10 }}>
              {pinned.map((p) => (
                <div
                  key={p.name}
                  style={{
                    width: 28,
                    height: 28,
                    borderRadius: 6,
                    background: p.color,
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    fontSize: 13,
                  }}
                >
                  {p.icon}
                </div>
              ))}
            </div>
            <div style={{ display: "flex", gap: 16, fontSize: 15, color: "rgba(255,255,255,0.72)" }}>
              <span>•••</span>
              <span>⚙</span>
              <span>⏻</span>
            </div>
          </div>
        </div>

        {/* Native Windows 11 Taskbar pill right below */}
        <div
          style={{
            width: 860,
            height: 52,
            borderRadius: 12,
            background: "rgba(32, 28, 42, 0.86)",
            border: "1px solid rgba(255,255,255,0.16)",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            gap: 12,
            transform: "rotateY(-5deg) rotateX(2deg)",
          }}
        >
          <div
            style={{
              width: 32,
              height: 32,
              borderRadius: 6,
              background: "linear-gradient(135deg, #0078D4, #60CDFF)",
              display: "grid",
              gridTemplateColumns: "1fr 1fr",
              gap: 2,
              padding: 6,
            }}
          >
            <div style={{ background: "white", borderRadius: 1 }} />
            <div style={{ background: "white", borderRadius: 1 }} />
            <div style={{ background: "white", borderRadius: 1 }} />
            <div style={{ background: "white", borderRadius: 1 }} />
          </div>
          <div
            style={{
              width: 195,
              height: 30,
              borderRadius: 15,
              background: "rgba(255,255,255,0.14)",
              border: "1px solid rgba(96,205,255,0.4)",
              display: "flex",
              alignItems: "center",
              padding: "0 14px",
              gap: 8,
              fontSize: 13,
              color: "white",
            }}
          >
            <span>🔍</span>
            <span>Search</span>
          </div>
          {["📁", "🌐", "♫", ">_"].map((ic, idx) => (
            <div
              key={idx}
              style={{
                width: 32,
                height: 32,
                borderRadius: 6,
                background: "rgba(255,255,255,0.08)",
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontSize: 16,
              }}
            >
              {ic}
            </div>
          ))}
        </div>
      </div>
    </AbsoluteFill>
  );
};
