import React from "react";
import {
  AbsoluteFill,
  interpolate,
  spring,
  useCurrentFrame,
  useVideoConfig,
  Sequence,
  Easing,
} from "remotion";

const FONT = "'Segoe UI Variable Display', 'Segoe UI', system-ui, -apple-system, sans-serif";

const AppLogo: React.FC<{ size?: number }> = ({ size = 96 }) => (
  <div
    style={{
      width: size,
      height: size,
      borderRadius: size * 0.24,
      background: "linear-gradient(135deg, #0078D4 0%, #60CDFF 100%)",
      display: "flex",
      alignItems: "center",
      justifyContent: "center",
      boxShadow: "0 20px 60px rgba(0, 120, 212, 0.55), inset 0 1px 1px rgba(255,255,255,0.45)",
    }}
  >
    <svg width={size * 0.56} height={size * 0.56} viewBox="0 0 64 64" fill="none">
      <circle cx="27" cy="27" r="15" stroke="white" strokeWidth="6" />
      <line x1="38.5" y1="38.5" x2="52" y2="52" stroke="white" strokeWidth="6" strokeLinecap="round" />
    </svg>
  </div>
);

const AmbientBg: React.FC<{ lightMode?: boolean }> = ({ lightMode = false }) => {
  const frame = useCurrentFrame();
  const driftX = Math.sin(frame / 140) * 70;
  const driftY = Math.cos(frame / 115) * 45;

  const bgBase = lightMode
    ? "linear-gradient(135deg, #DDE8F8 0%, #EFE8FA 52%, #D7E6F4 100%)"
    : "radial-gradient(circle at 50% 42%, #170F24 0%, #09070F 74%, #050408 100%)";

  return (
    <AbsoluteFill style={{ background: bgBase, overflow: "hidden" }}>
      <div
        style={{
          position: "absolute",
          width: 960,
          height: 960,
          borderRadius: "50%",
          left: 120 + driftX,
          top: -160 + driftY,
          background: `radial-gradient(circle, rgba(138, 43, 226, ${lightMode ? 0.14 : 0.24}) 0%, transparent 70%)`,
          filter: "blur(70px)",
        }}
      />
      <div
        style={{
          position: "absolute",
          width: 880,
          height: 880,
          borderRadius: "50%",
          right: 100 - driftX,
          bottom: -200 - driftY,
          background: `radial-gradient(circle, rgba(0, 145, 255, ${lightMode ? 0.18 : 0.2}) 0%, transparent 70%)`,
          filter: "blur(80px)",
        }}
      />
      <div
        style={{
          position: "absolute",
          inset: 0,
          backgroundImage:
            "linear-gradient(rgba(255,255,255,0.024) 1px, transparent 1px), linear-gradient(90deg, rgba(255,255,255,0.024) 1px, transparent 1px)",
          backgroundSize: "64px 64px",
          opacity: lightMode ? 0.3 : 0.55,
        }}
      />
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 1 (0.0s – 5.0s | 0..300): THE PAIN — unhurried editorial intro
// ============================================================================
const Scene1Pain: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const line1 = spring({ frame: frame - 8, fps, config: { damping: 16, stiffness: 120 } });
  const line2 = spring({ frame: frame - 55, fps, config: { damping: 16, stiffness: 120 } });
  const fadeOut = interpolate(frame, [260, 300], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  const tags = ["Bing web clutter", "Slow file indexing", "Misses your own files"];

  return (
    <AbsoluteFill
      style={{
        justifyContent: "center",
        alignItems: "center",
        fontFamily: FONT,
        opacity: fadeOut,
        padding: "0 140px",
      }}
    >
      <div
        style={{
          fontSize: 88,
          fontWeight: 750,
          letterSpacing: -2.6,
          color: "white",
          textAlign: "center",
          transform: `translateY(${(1 - line1) * 32}px)`,
          opacity: line1,
        }}
      >
        Windows 11 Search.
      </div>
      <div
        style={{
          fontSize: 52,
          fontWeight: 400,
          letterSpacing: -1.2,
          color: "#B4A4CC",
          marginTop: 14,
          textAlign: "center",
          transform: `translateY(${(1 - line2) * 24}px)`,
          opacity: line2,
        }}
      >
        Still convinced you wanted Bing.
      </div>

      <div style={{ display: "flex", gap: 18, marginTop: 48 }}>
        {tags.map((t, i) => {
          const s = spring({ frame: frame - 105 - i * 16, fps, config: { damping: 15, stiffness: 140 } });
          return (
            <div
              key={t}
              style={{
                padding: "14px 26px",
                borderRadius: 999,
                background: "rgba(255, 78, 108, 0.13)",
                border: "1px solid rgba(255, 96, 128, 0.34)",
                color: "#FFA6B6",
                fontSize: 23,
                fontWeight: 500,
                transform: `translateY(${(1 - s) * 22}px)`,
                opacity: s,
              }}
            >
              {t}
            </div>
          );
        })}
      </div>
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 2 (5.0s – 11.5s | 300..690): THE "FIXES" ROAST
// ============================================================================
const Scene2Roast: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const headerIn = spring({ frame: frame - 5, fps, config: { damping: 16, stiffness: 130 } });
  const card1 = spring({ frame: frame - 42, fps, config: { damping: 15, stiffness: 130 } });
  const card2 = spring({ frame: frame - 115, fps, config: { damping: 15, stiffness: 130 } });
  const fadeOut = interpolate(frame, [355, 390], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  const cardStyle: React.CSSProperties = {
    width: 680,
    padding: "42px 44px",
    borderRadius: 22,
    background: "rgba(255,255,255,0.055)",
    border: "1px solid rgba(255,255,255,0.13)",
    boxShadow: "0 24px 60px rgba(0,0,0,0.45)",
    display: "flex",
    flexDirection: "column",
    gap: 16,
  };

  return (
    <AbsoluteFill
      style={{
        justifyContent: "center",
        alignItems: "center",
        fontFamily: FONT,
        opacity: fadeOut,
        padding: "0 120px",
      }}
    >
      <div
        style={{
          fontSize: 54,
          fontWeight: 700,
          letterSpacing: -1.4,
          color: "white",
          marginBottom: 48,
          opacity: headerIn,
          transform: `translateY(${(1 - headerIn) * 20}px)`,
        }}
      >
        So you tried the usual fixes.
      </div>

      <div style={{ display: "flex", gap: 36 }}>
        <div
          style={{
            ...cardStyle,
            opacity: card1,
            transform: `translateY(${(1 - card1) * 32}px)`,
          }}
        >
          <div style={{ fontSize: 19, color: "#FFB86C", fontWeight: 650, letterSpacing: 1.2 }}>
            OPTION A — VOIDTOOLS EVERYTHING
          </div>
          <div style={{ fontSize: 36, fontWeight: 700, color: "white", lineHeight: 1.2 }}>
            Insanely fast engine.
          </div>
          <div style={{ fontSize: 24, color: "rgba(255,255,255,0.68)", lineHeight: 1.45 }}>
            Locked inside a separate retro window you completely forget exists.
          </div>
        </div>

        <div
          style={{
            ...cardStyle,
            opacity: card2,
            transform: `translateY(${(1 - card2) * 32}px)`,
          }}
        >
          <div style={{ fontSize: 19, color: "#FF79C6", fontWeight: 650, letterSpacing: 1.2 }}>
            OPTION B — PAY $7 FOR START11
          </div>
          <div style={{ fontSize: 36, fontWeight: 700, color: "white", lineHeight: 1.2 }}>
            Seven real dollars.
          </div>
          <div style={{ fontSize: 24, color: "rgba(255,255,255,0.68)", lineHeight: 1.45 }}>
            Just to make your Start menu look like Windows 11 — with cramped search results.
          </div>
        </div>
      </div>
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 3 (11.5s – 17.0s | 690..1020): THE REVEAL — Beat drops here!
// ============================================================================
const Scene3Reveal: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const logoIn = spring({ frame, fps, config: { damping: 13, stiffness: 120 } });
  const titleIn = spring({ frame: frame - 18, fps, config: { damping: 15, stiffness: 120 } });
  const subIn = spring({ frame: frame - 48, fps, config: { damping: 16, stiffness: 120 } });
  const fadeOut = interpolate(frame, [295, 330], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  const badges = ["1:1 Windows 11 Look", "<1ms Everything SDK", "Zero Explorer Injection", "Free & MIT"];

  return (
    <AbsoluteFill
      style={{
        justifyContent: "center",
        alignItems: "center",
        fontFamily: FONT,
        opacity: fadeOut,
      }}
    >
      <div
        style={{
          transform: `scale(${0.65 + logoIn * 0.35}) translateY(${(1 - logoIn) * 28}px)`,
          opacity: logoIn,
          marginBottom: 28,
        }}
      >
        <AppLogo size={126} />
      </div>

      <div
        style={{
          fontSize: 88,
          fontWeight: 750,
          letterSpacing: -2.6,
          background: "linear-gradient(180deg, #FFFFFF 0%, #D8E9FF 100%)",
          WebkitBackgroundClip: "text",
          WebkitTextFillColor: "transparent",
          transform: `translateY(${(1 - titleIn) * 26}px)`,
          opacity: titleIn,
        }}
      >
        AnotherEverythingStart
      </div>

      <div
        style={{
          fontSize: 32,
          color: "rgba(255,255,255,0.78)",
          marginTop: 16,
          maxWidth: 960,
          textAlign: "center",
          lineHeight: 1.35,
          transform: `translateY(${(1 - subIn) * 20}px)`,
          opacity: subIn,
        }}
      >
        Yes, another vibecoded app catered to your hyper-specific needs.
      </div>

      <div style={{ display: "flex", gap: 14, marginTop: 44 }}>
        {badges.map((b, i) => {
          const s = spring({ frame: frame - 82 - i * 12, fps, config: { damping: 15, stiffness: 150 } });
          return (
            <div
              key={b}
              style={{
                padding: "12px 24px",
                borderRadius: 999,
                background: "rgba(96, 205, 255, 0.12)",
                border: "1px solid rgba(96, 205, 255, 0.32)",
                color: "#DCF4FF",
                fontSize: 21,
                fontWeight: 550,
                transform: `translateY(${(1 - s) * 20}px)`,
                opacity: s,
              }}
            >
              {b}
            </div>
          );
        })}
      </div>
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 4 (17.0s – 25.5s | 1020..1530): TRUE 50/50 SIDE-BY-SIDE COMPARISON
// ============================================================================
const Scene4Comparison: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const enter = spring({ frame, fps, config: { damping: 16, stiffness: 120 } });
  const fadeOut = interpolate(frame, [475, 510], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  const query = "resume";
  const typedLen = frame < 45 ? 0 : Math.min(query.length, Math.floor((frame - 45) / 7) + 1);
  const typed = query.slice(0, typedLen);

  // Right side finds results instantly at frame 60; left side stalls until frame 195 then shows Bing clutter
  const oursReady = frame >= 60;
  const winReady = frame >= 195;
  const spinDeg = (frame * 6) % 360;

  return (
    <AbsoluteFill
      style={{
        fontFamily: FONT,
        padding: "64px 90px",
        opacity: enter * fadeOut,
        display: "flex",
        flexDirection: "column",
      }}
    >
      <div style={{ display: "flex", justifyContent: "space-between", alignItems: "baseline", marginBottom: 34 }}>
        <div style={{ fontSize: 48, fontWeight: 750, letterSpacing: -1.4, color: "white" }}>
          Same shortcut. Different universe.
        </div>
        <div style={{ fontSize: 22, color: "rgba(255,255,255,0.6)" }}>
          Typing <span style={{ color: "#60CDFF", fontWeight: 650 }}>"resume"</span>
        </div>
      </div>

      <div style={{ display: "flex", gap: 40, flex: 1 }}>
        {/* LEFT: Native Windows 11 Search */}
        <div
          style={{
            flex: 1,
            borderRadius: 18,
            background: "rgba(255,255,255,0.04)",
            border: "1px solid rgba(255, 96, 128, 0.28)",
            padding: 28,
            display: "flex",
            flexDirection: "column",
          }}
        >
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 18 }}>
            <span style={{ fontSize: 22, fontWeight: 650, color: "#FFA6B6" }}>Native Windows 11 Search</span>
            <span style={{ fontSize: 16, color: "rgba(255,255,255,0.45)" }}>
              {winReady ? "2,400ms" : typedLen > 0 ? "Searching..." : "Idle"}
            </span>
          </div>

          <div
            style={{
              height: 46,
              borderRadius: 23,
              background: "rgba(0,0,0,0.42)",
              border: "1px solid rgba(255,255,255,0.14)",
              display: "flex",
              alignItems: "center",
              padding: "0 18px",
              gap: 10,
              fontSize: 18,
              color: "white",
              marginBottom: 24,
            }}
          >
            <span>🔍</span>
            <span>{typed || "Type here to search"}</span>
          </div>

          {typedLen > 0 && !winReady && (
            <div style={{ flex: 1, display: "flex", flexDirection: "column", alignItems: "center", justifyContent: "center", gap: 16 }}>
              <div
                style={{
                  width: 38,
                  height: 38,
                  borderRadius: "50%",
                  border: "3px solid rgba(255,255,255,0.14)",
                  borderTopColor: "#FF7999",
                  transform: `rotate(${spinDeg}deg)`,
                }}
              />
              <span style={{ fontSize: 18, color: "rgba(255,255,255,0.5)" }}>Asking Bing what a resume is...</span>
            </div>
          )}

          {winReady && (
            <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
              <div style={{ fontSize: 13, fontWeight: 650, color: "rgba(255,255,255,0.5)" }}>Best match</div>
              <div
                style={{
                  padding: "16px 18px",
                  borderRadius: 10,
                  background: "rgba(255, 78, 108, 0.12)",
                  border: "1px solid rgba(255, 96, 128, 0.25)",
                  display: "flex",
                  alignItems: "center",
                  gap: 14,
                }}
              >
                <span style={{ fontSize: 26 }}>🌐</span>
                <div>
                  <div style={{ fontSize: 17, fontWeight: 650, color: "white" }}>resume — See web results</div>
                  <div style={{ fontSize: 13, color: "rgba(255,255,255,0.6)" }}>Microsoft Bing • Opens Microsoft Edge</div>
                </div>
              </div>

              <div style={{ fontSize: 13, fontWeight: 650, color: "rgba(255,255,255,0.5)", marginTop: 10 }}>
                Microsoft Store (Sponsored)
              </div>
              {["Resume Builder Pro — $9.99", "CV Maker Templates Free", "Bing: How to write a resume"].map((r) => (
                <div
                  key={r}
                  style={{
                    padding: "13px 16px",
                    borderRadius: 8,
                    background: "rgba(255,255,255,0.04)",
                    fontSize: 15.5,
                    color: "rgba(255,255,255,0.7)",
                  }}
                >
                  {r}
                </div>
              ))}
              <div style={{ marginTop: 18, fontSize: 16, color: "#FF8FA3", fontStyle: "italic" }}>
                Your actual Resume_2026.pdf? Nowhere to be found.
              </div>
            </div>
          )}
        </div>

        {/* RIGHT: AnotherEverythingStart */}
        <div
          style={{
            flex: 1,
            borderRadius: 18,
            background: "rgba(38, 36, 46, 0.78)",
            border: "1px solid rgba(96, 205, 255, 0.42)",
            boxShadow: "0 24px 70px rgba(0, 120, 212, 0.25)",
            padding: 28,
            display: "flex",
            flexDirection: "column",
          }}
        >
          <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: 18 }}>
            <span style={{ fontSize: 22, fontWeight: 700, color: "#60CDFF" }}>AnotherEverythingStart</span>
            <span
              style={{
                padding: "4px 12px",
                borderRadius: 999,
                background: "rgba(52, 211, 153, 0.18)",
                color: "#6EE7B7",
                fontSize: 15,
                fontWeight: 650,
              }}
            >
              {oursReady ? "0.4 ms" : "Ready"}
            </span>
          </div>

          <div
            style={{
              height: 46,
              borderRadius: 23,
              background: "rgba(12,10,18,0.58)",
              border: "1px solid rgba(96, 205, 255, 0.35)",
              display: "flex",
              alignItems: "center",
              padding: "0 18px",
              gap: 10,
              fontSize: 18,
              color: "white",
              marginBottom: 24,
            }}
          >
            <span style={{ color: "#60CDFF" }}>🔍</span>
            <span>{typed || "Search for apps, settings, and files"}</span>
          </div>

          {oursReady && (
            <div style={{ display: "flex", flexDirection: "column", gap: 12 }}>
              <div style={{ fontSize: 13, fontWeight: 650, color: "rgba(255,255,255,0.65)" }}>Best match</div>
              <div
                style={{
                  padding: "16px 18px",
                  borderRadius: 10,
                  background: "rgba(96, 205, 255, 0.14)",
                  border: "1px solid rgba(96, 205, 255, 0.35)",
                  display: "flex",
                  alignItems: "center",
                  gap: 14,
                }}
              >
                <div style={{ width: 4, height: 28, borderRadius: 2, background: "#60CDFF" }} />
                <div
                  style={{
                    width: 42,
                    height: 42,
                    borderRadius: 8,
                    background: "#EF4444",
                    display: "flex",
                    alignItems: "center",
                    justifyContent: "center",
                    fontSize: 14,
                    fontWeight: 800,
                    color: "white",
                  }}
                >
                  PDF
                </div>
                <div style={{ flex: 1 }}>
                  <div style={{ fontSize: 17.5, fontWeight: 700, color: "white" }}>Resume_2026.pdf</div>
                  <div style={{ fontSize: 13.5, color: "rgba(255,255,255,0.72)" }}>C:\Users\Alex\Documents\Career</div>
                </div>
                <span style={{ fontSize: 13, color: "#6EE7B7", fontWeight: 600 }}>1 click to open</span>
              </div>

              <div style={{ fontSize: 13, fontWeight: 650, color: "rgba(255,255,255,0.55)", marginTop: 8 }}>
                Files &amp; Folders
              </div>
              {[
                ["Resume_2026_Final.docx", "C:\\Users\\Alex\\Documents\\Career", "DOCX"],
                ["Resume_Portfolio", "C:\\Users\\Alex\\Projects", "Folder"],
                ["Cover_Letter_Resume.pdf", "C:\\Users\\Alex\\Downloads", "PDF"],
              ].map(([n, p, b]) => (
                <div
                  key={n}
                  style={{
                    padding: "12px 16px",
                    borderRadius: 8,
                    background: "rgba(255,255,255,0.06)",
                    display: "flex",
                    justifyContent: "space-between",
                    alignItems: "center",
                  }}
                >
                  <div>
                    <div style={{ fontSize: 15.5, fontWeight: 600, color: "white" }}>{n}</div>
                    <div style={{ fontSize: 12.5, color: "rgba(255,255,255,0.58)" }}>{p}</div>
                  </div>
                  <span style={{ fontSize: 12, color: "rgba(255,255,255,0.5)" }}>{b}</span>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </AbsoluteFill>
  );
};

// Reusable Mockup Data for Rapid 6-Query Showcase + Macro + Themes
interface DemoCase {
  query: string;
  headline: string;
  subline: string;
  tag: string;
  best: { name: string; sub: string; badge: string; color: string; icon: string; path: string; meta: string };
  more: { name: string; sub: string; badge: string; color: string; icon: string }[];
}

const DEMO_CASES: DemoCase[] = [
  {
    query: "resume",
    headline: "Any file. Instantly.",
    subline: "Powered by Everything's <1ms NTFS index with full readable paths.",
    tag: "FILES",
    best: {
      name: "Resume_2026.pdf",
      sub: "C:\\Users\\Alex\\Documents\\Career",
      badge: "PDF File",
      color: "#EF4444",
      icon: "PDF",
      path: "C:\\Users\\Alex\\Documents\\Career\\Resume_2026.pdf",
      meta: "PDF File • 248 KB • Today",
    },
    more: [
      { name: "Resume_2026_Final.docx", sub: "C:\\Users\\Alex\\Documents\\Career", badge: "DOCX", color: "#2563EB", icon: "W" },
      { name: "Resume_Assets", sub: "C:\\Users\\Alex\\Projects\\Portfolio", badge: "Folder", color: "#F5B841", icon: "📁" },
      { name: "Old_Resume_2024.pdf", sub: "C:\\Users\\Alex\\Documents\\Archive", badge: "PDF", color: "#EF4444", icon: "PDF" },
    ],
  },
  {
    query: "bluetooth",
    headline: "Windows Settings intact.",
    subline: "65+ native ms-settings & Control Panel pages — zero muscle memory lost.",
    tag: "SETTINGS",
    best: {
      name: "Bluetooth & devices",
      sub: "System settings",
      badge: "Settings",
      color: "#0078D4",
      icon: "ᛒ",
      path: "ms-settings:bluetooth",
      meta: "Windows 11 System Settings",
    },
    more: [
      { name: "Sound settings", sub: "System settings", badge: "Settings", color: "#0284C7", icon: "🔊" },
      { name: "Mouse settings", sub: "System settings", badge: "Settings", color: "#0284C7", icon: "🖱" },
      { name: "Printers & scanners", sub: "System settings", badge: "Settings", color: "#0284C7", icon: "🖨" },
    ],
  },
  {
    query: "spotify",
    headline: "Store & Win32 apps.",
    subline: "Indexes shell:AppsFolder so Microsoft Store apps launch with real icons.",
    tag: "APPS",
    best: {
      name: "Spotify",
      sub: "App",
      badge: "Store App",
      color: "#1DB954",
      icon: "♫",
      path: "shell:AppsFolder\\SpotifyAB.SpotifyMusic!Spotify",
      meta: "Microsoft Store App • Instant launch",
    },
    more: [
      { name: "Spotify_Playlists", sub: "C:\\Users\\Alex\\Music", badge: "Folder", color: "#F5B841", icon: "📁" },
      { name: "Sound settings", sub: "System settings", badge: "Settings", color: "#0284C7", icon: "🔊" },
    ],
  },
  {
    query: "display",
    headline: "Every tweak, 1 keystroke.",
    subline: "Refresh rate, HDR, scaling, night light — right at Best match #1.",
    tag: "SETTINGS",
    best: {
      name: "Display settings",
      sub: "System settings",
      badge: "Settings",
      color: "#0078D4",
      icon: "🖥",
      path: "ms-settings:display",
      meta: "Resolution, Refresh Rate & HDR",
    },
    more: [
      { name: "View advanced display info", sub: "System settings", badge: "Settings", color: "#0284C7", icon: "ℹ" },
      { name: "Graphics settings", sub: "System settings", badge: "Settings", color: "#0284C7", icon: "⚡" },
      { name: "Night light", sub: "System settings", badge: "Settings", color: "#7C3AED", icon: "🌙" },
    ],
  },
  {
    query: "clips",
    headline: "Folders & media.",
    subline: "Jump straight into deep folders or preview images right in the side pane.",
    tag: "FOLDERS",
    best: {
      name: "Gameplay_Clips",
      sub: "E:\\Videos\\Captures",
      badge: "File folder",
      color: "#F5B841",
      icon: "📁",
      path: "E:\\Videos\\Captures\\Gameplay_Clips",
      meta: "File folder • 42 items",
    },
    more: [
      { name: "Clip_2026_Highlight.mp4", sub: "E:\\Videos\\Captures\\Gameplay_Clips", badge: "MP4", color: "#EC4899", icon: "▶" },
      { name: "Thumbnail_Clips.png", sub: "E:\\Videos\\Captures", badge: "PNG", color: "#10B981", icon: "🖼" },
    ],
  },
  {
    query: "terminal",
    headline: "Dev tools & admin.",
    subline: "Launch apps, run as administrator, or copy full paths with one click.",
    tag: "POWER USER",
    best: {
      name: "Windows Terminal",
      sub: "App",
      badge: "App",
      color: "#334155",
      icon: ">_",
      path: "C:\\Users\\Alex\\AppData\\Local\\Microsoft\\WindowsApps\\wt.exe",
      meta: "App • Run as administrator supported",
    },
    more: [
      { name: "PowerShell", sub: "App", badge: "App", color: "#0369A1", icon: "PS" },
      { name: "Command Prompt", sub: "App", badge: "App", color: "#1E293B", icon: "C:" },
      { name: "Developer settings", sub: "System settings", badge: "Settings", color: "#0078D4", icon: "{}" },
    ],
  },
];

const CompactSearchWindow: React.FC<{
  demo: DemoCase;
  typedText: string;
  theme: "dark" | "purple" | "light";
  grouped?: boolean;
}> = ({ demo, typedText, theme, grouped = true }) => {
  const isLight = theme === "light";
  const bg =
    theme === "purple"
      ? "rgba(86, 36, 102, 0.82)"
      : theme === "dark"
      ? "rgba(32, 32, 36, 0.86)"
      : "rgba(244, 246, 250, 0.90)";
  const border = isLight ? "rgba(0,0,0,0.12)" : "rgba(255,255,255,0.18)";
  const fg = isLight ? "#18181B" : "#FFFFFF";
  const fgMuted = isLight ? "rgba(24,24,27,0.62)" : "rgba(255,255,255,0.65)";
  const cardBg = isLight ? "rgba(0,0,0,0.05)" : "rgba(255,255,255,0.10)";
  const searchBg = isLight ? "rgba(255,255,255,0.78)" : "rgba(14, 10, 22, 0.56)";

  return (
    <div
      style={{
        width: 900,
        height: 620,
        borderRadius: 14,
        background: bg,
        border: `1px solid ${border}`,
        boxShadow: "0 36px 95px rgba(0,0,0,0.55)",
        display: "flex",
        flexDirection: "column",
        overflow: "hidden",
        fontFamily: FONT,
        color: fg,
      }}
    >
      {/* Search Pill */}
      <div style={{ padding: "22px 26px 14px" }}>
        <div
          style={{
            height: 44,
            borderRadius: 22,
            background: searchBg,
            border: `1px solid ${border}`,
            display: "flex",
            alignItems: "center",
            padding: "0 18px",
            gap: 12,
          }}
        >
          <span style={{ color: "#60CDFF", fontSize: 18 }}>🔍</span>
          <span style={{ fontSize: 17, fontWeight: 500 }}>
            {typedText}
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
      </div>

      {/* Filter Bar */}
      <div style={{ padding: "0 26px 14px", display: "flex", justifyContent: "space-between", alignItems: "center" }}>
        <div style={{ display: "flex", gap: 8 }}>
          {["All", "Apps", "Settings", "Files", "Folders"].map((f, i) => (
            <div
              key={f}
              style={{
                padding: "6px 15px",
                borderRadius: 16,
                fontSize: 13,
                fontWeight: 600,
                background: i === 0 ? "#60CDFF" : cardBg,
                color: i === 0 ? "#09111A" : fg,
              }}
            >
              {f}
            </div>
          ))}
        </div>
        <div style={{ display: "flex", alignItems: "center", gap: 10 }}>
          <span style={{ fontSize: 12, color: fgMuted }}>0.4 ms</span>
          <div
            style={{
              padding: "5px 12px",
              borderRadius: 14,
              fontSize: 12,
              fontWeight: 600,
              background: grouped ? "rgba(96,205,255,0.24)" : cardBg,
              color: grouped ? (isLight ? "#005A9E" : "#9CE0FF") : fgMuted,
            }}
          >
            {grouped ? "Grouped" : "Flat"}
          </div>
        </div>
      </div>

      {/* Split Results + Preview */}
      <div style={{ flex: 1, padding: "0 26px 18px", display: "flex", gap: 16 }}>
        <div style={{ flex: 1, display: "flex", flexDirection: "column", gap: 9 }}>
          <div style={{ fontSize: 12, fontWeight: 650, color: fgMuted, marginLeft: 4 }}>Best match</div>
          <div
            style={{
              padding: "13px 14px",
              borderRadius: 10,
              background: isLight ? "rgba(0,120,212,0.12)" : "rgba(255,255,255,0.15)",
              border: `1px solid ${border}`,
              display: "flex",
              alignItems: "center",
              gap: 12,
            }}
          >
            <div style={{ width: 3.5, height: 24, borderRadius: 2, background: "#60CDFF" }} />
            <div
              style={{
                width: 38,
                height: 38,
                borderRadius: 8,
                background: demo.best.color,
                display: "flex",
                alignItems: "center",
                justifyContent: "center",
                fontSize: 15,
                fontWeight: 800,
                color: "white",
              }}
            >
              {demo.best.icon}
            </div>
            <div style={{ flex: 1 }}>
              <div style={{ fontSize: 15.5, fontWeight: 650 }}>{demo.best.name}</div>
              <div style={{ fontSize: 12, color: fgMuted }}>{demo.best.sub}</div>
            </div>
            <span style={{ fontSize: 12, color: fgMuted }}>{demo.best.badge}</span>
          </div>

          <div style={{ fontSize: 12, fontWeight: 650, color: fgMuted, marginLeft: 4, marginTop: 6 }}>
            {grouped ? demo.more[0]?.badge + " & More" : "More results"}
          </div>
          {demo.more.map((m) => (
            <div
              key={m.name}
              style={{
                padding: "10px 12px",
                borderRadius: 8,
                background: cardBg,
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
                  fontSize: 12,
                  fontWeight: 700,
                  color: "white",
                }}
              >
                {m.icon}
              </div>
              <div style={{ flex: 1, overflow: "hidden" }}>
                <div style={{ fontSize: 14, fontWeight: 550 }}>{m.name}</div>
                <div style={{ fontSize: 11.5, color: fgMuted }}>{m.sub}</div>
              </div>
              <span style={{ fontSize: 11.5, color: fgMuted }}>{m.badge}</span>
            </div>
          ))}
        </div>

        {/* Slim Right Preview */}
        <div
          style={{
            width: 255,
            borderRadius: 10,
            background: cardBg,
            border: `1px solid ${border}`,
            padding: 16,
            display: "flex",
            flexDirection: "column",
            alignItems: "center",
          }}
        >
          <div
            style={{
              width: 60,
              height: 60,
              borderRadius: 14,
              background: demo.best.color,
              display: "flex",
              alignItems: "center",
              justifyContent: "center",
              fontSize: 24,
              fontWeight: 800,
              color: "white",
              marginTop: 6,
              marginBottom: 12,
            }}
          >
            {demo.best.icon}
          </div>
          <div style={{ fontSize: 15, fontWeight: 650, textAlign: "center" }}>{demo.best.name}</div>
          <div style={{ fontSize: 11.5, color: fgMuted, textAlign: "center", marginTop: 4 }}>{demo.best.meta}</div>
          <div style={{ width: "100%", height: 1, background: border, margin: "14px 0 10px" }} />
          <div style={{ width: "100%", fontSize: 11, color: fgMuted, marginBottom: 3 }}>Location</div>
          <div style={{ width: "100%", fontSize: 11.5, wordBreak: "break-all", marginBottom: 14, opacity: 0.9 }}>
            {demo.best.path}
          </div>
          {["↗  Open", "📁  Open file location", "📋  Copy full path", "🛡  Run as administrator"].map((a) => (
            <div key={a} style={{ width: "100%", padding: "7px 8px", fontSize: 12.5 }}>
              {a}
            </div>
          ))}
        </div>
      </div>
    </div>
  );
};

// ============================================================================
// SCENE 5 (25.5s – 37.5s | 1530..2250): RAPID 6-QUERY SHOWCASE (Left Copy + Right UI!)
// ============================================================================
const Scene5Showcase: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const perCase = 120; // 2.0s per query x 6 queries = 12s crisp rhythm!
  const idx = Math.min(DEMO_CASES.length - 1, Math.floor(frame / perCase));
  const localFrame = frame - idx * perCase;
  const demo = DEMO_CASES[idx];

  const chars = Math.min(demo.query.length, Math.floor(localFrame / 4) + 1);
  const typed = demo.query.slice(0, chars);

  const textSpring = spring({ frame: localFrame, fps, config: { damping: 16, stiffness: 150 } });
  const fadeOut = interpolate(frame, [690, 720], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  return (
    <AbsoluteFill
      style={{
        fontFamily: FONT,
        display: "flex",
        flexDirection: "row",
        alignItems: "center",
        padding: "0 95px",
        gap: 64,
        opacity: fadeOut,
      }}
    >
      {/* LEFT EDITORIAL COLUMN (Zero fighting with UI!) */}
      <div style={{ width: 640, display: "flex", flexDirection: "column" }}>
        <div
          style={{
            display: "inline-flex",
            alignSelf: "flex-start",
            padding: "6px 16px",
            borderRadius: 999,
            background: "rgba(96, 205, 255, 0.14)",
            border: "1px solid rgba(96, 205, 255, 0.35)",
            color: "#60CDFF",
            fontSize: 15,
            fontWeight: 700,
            letterSpacing: 1.5,
            marginBottom: 20,
          }}
        >
          {demo.tag}  •  0{idx + 1} / 06
        </div>

        <div
          style={{
            fontSize: 64,
            fontWeight: 750,
            letterSpacing: -1.8,
            color: "white",
            lineHeight: 1.1,
            transform: `translateY(${(1 - textSpring) * 18}px)`,
            opacity: textSpring,
          }}
        >
          {demo.headline}
        </div>

        <div
          style={{
            fontSize: 26,
            color: "rgba(255,255,255,0.72)",
            marginTop: 22,
            lineHeight: 1.45,
            transform: `translateY(${(1 - textSpring) * 14}px)`,
            opacity: textSpring,
          }}
        >
          {demo.subline}
        </div>

        {/* Progress dots */}
        <div style={{ display: "flex", gap: 10, marginTop: 42 }}>
          {DEMO_CASES.map((d, i) => (
            <div
              key={d.query}
              style={{
                width: i === idx ? 42 : 12,
                height: 8,
                borderRadius: 4,
                background: i === idx ? "#60CDFF" : "rgba(255,255,255,0.22)",
              }}
            />
          ))}
        </div>
      </div>

      {/* RIGHT 3D UI COLUMN */}
      <div
        style={{
          flex: 1,
          display: "flex",
          justifyContent: "center",
          perspective: 1400,
        }}
      >
        <div style={{ transform: "rotateY(-6deg) rotateX(2deg) scale(1.02)" }}>
          <CompactSearchWindow demo={demo} typedText={typed} theme="dark" />
        </div>
      </div>
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 6 (37.5s – 43.5s | 2250..2610): MACRO CLOSE-UP SHOT (Preview & Actions)
// ============================================================================
const Scene6Macro: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const enter = spring({ frame, fps, config: { damping: 16, stiffness: 120 } });
  const panX = interpolate(frame, [0, 360], [60, -140], { easing: Easing.inOut(Easing.cubic) });
  const panY = interpolate(frame, [0, 360], [30, -35], { easing: Easing.inOut(Easing.cubic) });
  const fadeOut = interpolate(frame, [325, 360], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  return (
    <AbsoluteFill
      style={{
        fontFamily: FONT,
        display: "flex",
        flexDirection: "row",
        alignItems: "center",
        padding: "0 95px",
        gap: 64,
        opacity: enter * fadeOut,
      }}
    >
      <div style={{ width: 620, zIndex: 2 }}>
        <div style={{ fontSize: 16, color: "#60CDFF", fontWeight: 700, letterSpacing: 1.5, marginBottom: 16 }}>
          BUILT FOR SPEED
        </div>
        <div style={{ fontSize: 62, fontWeight: 750, letterSpacing: -1.8, color: "white", lineHeight: 1.1 }}>
          Everything in one glance.
        </div>
        <div style={{ fontSize: 26, color: "rgba(255,255,255,0.72)", marginTop: 22, lineHeight: 1.5 }}>
          Full readable paths, instant preview pane, Grouped or Flat sorting, and native right-click actions — without crashing Explorer.
        </div>
      </div>

      {/* Macro cropped & zoomed UI showcase */}
      <div
        style={{
          flex: 1,
          height: 760,
          borderRadius: 24,
          overflow: "hidden",
          border: "1px solid rgba(255,255,255,0.16)",
          background: "rgba(0,0,0,0.35)",
          display: "flex",
          alignItems: "center",
          justifyContent: "center",
          boxShadow: "0 30px 90px rgba(0,0,0,0.55)",
        }}
      >
        <div style={{ transform: `scale(1.42) translate(${panX}px, ${panY}px)` }}>
          <CompactSearchWindow demo={DEMO_CASES[0]} typedText="resume" theme="purple" grouped={frame < 180} />
        </div>
      </div>
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 7 (43.5s – 49.5s | 2610..2970): LIVE THEME MORPH + MULTI-MONITOR
// ============================================================================
const Scene7Themes: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const theme: "purple" | "dark" | "light" =
    frame < 120 ? "purple" : frame < 240 ? "dark" : "light";
  const isLight = theme === "light";

  const themeLabel =
    theme === "purple"
      ? "Your Windows Accent."
      : theme === "dark"
      ? "Dark Frosted Acrylic."
      : "Light Mode. (If you insist.)";

  const enter = spring({ frame, fps, config: { damping: 16, stiffness: 120 } });
  const fadeOut = interpolate(frame, [325, 360], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  return (
    <AbsoluteFill
      style={{
        fontFamily: FONT,
        display: "flex",
        flexDirection: "row",
        alignItems: "center",
        padding: "0 95px",
        gap: 64,
        opacity: enter * fadeOut,
      }}
    >
      <div style={{ width: 620 }}>
        <div
          style={{
            fontSize: 16,
            color: isLight ? "#0067C0" : "#60CDFF",
            fontWeight: 700,
            letterSpacing: 1.5,
            marginBottom: 16,
          }}
        >
          ADAPTIVE FLUENT DESIGN
        </div>
        <div
          style={{
            fontSize: 60,
            fontWeight: 750,
            letterSpacing: -1.8,
            color: isLight ? "#141418" : "white",
            lineHeight: 1.12,
          }}
        >
          {themeLabel}
        </div>
        <div
          style={{
            fontSize: 25,
            color: isLight ? "rgba(20,20,24,0.72)" : "rgba(255,255,255,0.72)",
            marginTop: 22,
            lineHeight: 1.48,
          }}
        >
          Reads your live Windows 11 theme automatically. Works across every monitor, auto-heals hooks after sleep, and lets you restore stock Windows Start in 1 click.
        </div>
      </div>

      <div style={{ flex: 1, display: "flex", justifyContent: "center" }}>
        <CompactSearchWindow demo={DEMO_CASES[2]} typedText="spotify" theme={theme} />
      </div>
    </AbsoluteFill>
  );
};

// ============================================================================
// SCENE 8 (49.5s – 55.0s | 2970..3300): APPLE-KEYNOTE DEADPAN OUTRO
// ============================================================================
const Scene8Outro: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();

  const pop = spring({ frame, fps, config: { damping: 14, stiffness: 120 } });
  const fadeOut = interpolate(frame, [285, 330], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });

  return (
    <AbsoluteFill
      style={{
        justifyContent: "center",
        alignItems: "center",
        fontFamily: FONT,
        opacity: pop * fadeOut,
        transform: `scale(${0.92 + pop * 0.08})`,
      }}
    >
      <AppLogo size={120} />
      <div
        style={{
          fontSize: 82,
          fontWeight: 750,
          letterSpacing: -2.4,
          color: "white",
          marginTop: 28,
        }}
      >
        AnotherEverythingStart
      </div>
      <div
        style={{
          fontSize: 30,
          color: "rgba(255,255,255,0.74)",
          marginTop: 12,
        }}
      >
        Free • Open Source (MIT) • Probably Over-Engineered
      </div>
      <div
        style={{
          marginTop: 40,
          padding: "18px 38px",
          borderRadius: 999,
          background: "linear-gradient(135deg, #0078D4 0%, #3AB4FF 100%)",
          color: "white",
          fontSize: 25,
          fontWeight: 650,
          boxShadow: "0 16px 46px rgba(0, 120, 212, 0.52)",
        }}
      >
        AnotherEverythingStart-Setup-1.0.0.exe
      </div>
    </AbsoluteFill>
  );
};

export const Trailer: React.FC = () => {
  const frame = useCurrentFrame();
  const lightMode = frame >= 2850 && frame < 2970;

  return (
    <AbsoluteFill>
      <AmbientBg lightMode={lightMode} />
      <Sequence from={0} durationInFrames={300}>
        <Scene1Pain />
      </Sequence>
      <Sequence from={300} durationInFrames={390}>
        <Scene2Roast />
      </Sequence>
      <Sequence from={690} durationInFrames={330}>
        <Scene3Reveal />
      </Sequence>
      <Sequence from={1020} durationInFrames={510}>
        <Scene4Comparison />
      </Sequence>
      <Sequence from={1530} durationInFrames={720}>
        <Scene5Showcase />
      </Sequence>
      <Sequence from={2250} durationInFrames={360}>
        <Scene6Macro />
      </Sequence>
      <Sequence from={2610} durationInFrames={360}>
        <Scene7Themes />
      </Sequence>
      <Sequence from={2970} durationInFrames={330}>
        <Scene8Outro />
      </Sequence>
    </AbsoluteFill>
  );
};
