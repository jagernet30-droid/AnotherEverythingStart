import React from "react";
import { Composition } from "remotion";
import { Trailer } from "./Trailer";
import { MainCover } from "./MainCover";

export const RemotionRoot: React.FC = () => {
  return (
    <>
      <Composition
        id="Trailer"
        component={Trailer}
        durationInFrames={3300} // 55 seconds @ 60fps
        fps={60}
        width={1920}
        height={1080}
      />
      <Composition
        id="MainCover"
        component={MainCover}
        durationInFrames={1}
        fps={60}
        width={1920}
        height={1080}
      />
    </>
  );
};
