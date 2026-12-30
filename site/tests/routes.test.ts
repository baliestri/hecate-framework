import { describe, expect, it } from "vitest";
import { docPath, pageSlug, resolveWikiImage, resolveWikiLink, toNewestLinks } from "../src/lib/routes.ts";

const files = new Set([
  "README.md",
  "tests/Smoke/Smoke.csproj",
  "wiki/Home.md",
  "wiki/Graphics.md",
  "wiki/Engine.md",
  "wiki/prototypes/Coverage.md",
  "wiki/prototypes/lighting/Home.md",
  "wiki/prototypes/scene/Home.md"
]);
const link = (url: string, from = "wiki/Graphics.md", version = "v2026.12.0"): string | undefined =>
  resolveWikiLink({ url, from, version, files });

describe("pageSlug", () => {
  it("uses the path in lowercase, without the extension", () => {
    expect(pageSlug("Getting-Started.md")).toBe("getting-started");
    expect(pageSlug("prototypes/Coverage.md")).toBe("prototypes/coverage");
  });

  it("makes Home the index of a version", () => {
    expect(pageSlug("Home.md")).toBe("");
  });

  it("makes the Home of a folder the page of the folder", () => {
    expect(pageSlug("prototypes/lighting/Home.md")).toBe("prototypes/lighting");
    expect(pageSlug("prototypes/Smart-Home.md")).toBe("prototypes/smart-home");
  });
});

describe("docPath", () => {
  it("names the version when there is one", () => {
    expect(docPath("graphics", "v2026.12.0")).toBe("/docs/v2026.12.0/graphics");
    expect(docPath("", "v2026.12.0")).toBe("/docs/v2026.12.0");
  });

  it("omits the version for the newest", () => {
    expect(docPath("graphics")).toBe("/docs/graphics");
    expect(docPath("")).toBe("/docs");
  });
});

describe("resolveWikiLink", () => {
  it("leaves external links and anchors of the same page alone", () => {
    expect(link("https://example.com/a.md")).toBeUndefined();
    expect(link("mailto:someone@example.com")).toBeUndefined();
    expect(link("#rendering")).toBeUndefined();
  });

  it("keeps the version and the anchor", () => {
    expect(link("Engine.md#camera")).toBe("/docs/v2026.12.0/engine#camera");
    expect(link("./Engine.md")).toBe("/docs/v2026.12.0/engine");
  });

  it("resolves from the folder of the page", () => {
    expect(link("prototypes/lighting/Home.md")).toBe("/docs/v2026.12.0/prototypes/lighting");
    expect(link("../Coverage.md", "wiki/prototypes/lighting/Home.md")).toBe("/docs/v2026.12.0/prototypes/coverage");
    expect(link("../../Graphics.md#rendering", "wiki/prototypes/lighting/Home.md")).toBe(
      "/docs/v2026.12.0/graphics#rendering"
    );
  });

  it("corrects a heading that a release got wrong, only in that release", () => {
    expect(link("prototypes/scene/Home.md#the-model")).toBe("/docs/v2026.12.0/prototypes/scene#the-models");
    expect(link("prototypes/scene/Home.md#the-model", "wiki/Engine.md", "next")).toBe(
      "/docs/next/prototypes/scene#the-model"
    );
  });

  it("sends Home to the index of the version", () => {
    expect(link("Home.md")).toBe("/docs/v2026.12.0");
  });

  it("sends other files to GitHub, at the tag", () => {
    expect(link("../README.md#prototypes")).toBe(
      "https://github.com/baliestri/sylphie-framework/blob/v2026.12.0/README.md#prototypes"
    );
    expect(link("../tests/Smoke")).toBe("https://github.com/baliestri/sylphie-framework/tree/v2026.12.0/tests/Smoke");
  });

  it("uses develop on GitHub for what was not released", () => {
    expect(link("../README.md", "wiki/Graphics.md", "next")).toBe(
      "https://github.com/baliestri/sylphie-framework/blob/develop/README.md"
    );
  });

  it("fails for a file the version does not have", () => {
    expect(() => link("Physics.md")).toThrow(
      "wiki/Graphics.md of v2026.12.0 links to Physics.md, which does not exist"
    );
  });
});

describe("resolveWikiImage", () => {
  const night = { url: "/wiki/night-0123456789.png", width: 1280, height: 720 };
  const images = { "wiki/prototypes/lighting/night.png": night };
  const image = (url: string, from: string): unknown => resolveWikiImage({ url, from, version: "v2026.12.0", images });

  it("resolves from the folder of the page", () => {
    expect(image("night.png", "wiki/prototypes/lighting/Home.md")).toEqual(night);
    expect(image("prototypes/lighting/night.png", "wiki/Graphics.md")).toEqual(night);
  });

  it("leaves external images alone", () => {
    expect(image("https://example.com/a.png", "wiki/Graphics.md")).toBeUndefined();
  });

  it("fails for an image the version does not have", () => {
    expect(() => image("night.png", "wiki/Graphics.md")).toThrow(
      "wiki/Graphics.md of v2026.12.0 shows night.png, which does not exist"
    );
  });
});

describe("toNewestLinks", () => {
  it("removes only the version it is given", () => {
    const html =
      '<a href="/docs/v2026.12.0/queries#a">a</a><a href="/docs/v2026.12.0">b</a><a href="/docs/v2026.12.0#c">c</a><a href="/docs/v2026.12.01/x">d</a><code>/docs/v2026.12.0/x</code>';
    expect(toNewestLinks(html, "v2026.12.0")).toBe(
      '<a href="/docs/queries#a">a</a><a href="/docs">b</a><a href="/docs#c">c</a><a href="/docs/v2026.12.01/x">d</a><code>/docs/v2026.12.0/x</code>'
    );
  });
});
