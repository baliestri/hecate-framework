import { execFileSync } from "node:child_process";
import { existsSync, mkdirSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { devNull, tmpdir } from "node:os";
import { dirname, join } from "node:path";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { extractVersions } from "../scripts/extract-versions.ts";

let root: string;
let repository: string;
let output: string;
let images: string;

const git = (...args: string[]): string =>
  execFileSync("git", ["-C", repository, "-c", "user.name=Test", "-c", "user.email=test@example.com", ...args], {
    encoding: "utf8",
    // The configuration of the machine can sign commits or run hooks.
    env: { ...process.env, GIT_CONFIG_GLOBAL: devNull, GIT_CONFIG_SYSTEM: devNull }
  });
const write = (path: string, content: string | Uint8Array): void => {
  mkdirSync(dirname(join(repository, path)), { recursive: true });
  writeFileSync(join(repository, path), content);
};
const commit = (tag?: string): void => {
  git("add", "--all");
  git("commit", "--quiet", "--allow-empty", "--message", tag ?? "change");
  if (tag) git("tag", tag);
};
const read = (path: string): string => readFileSync(join(output, path), "utf8");
const names = (): string[] => (JSON.parse(read("versions.json")) as { name: string }[]).map((version) => version.name);

/** The start of a PNG file, which has its size, and something that makes it different from others. */
const png = (width: number, height: number, content = ""): Buffer => {
  const header = Buffer.from("89504e470d0a1a0a0000000d49484452" + "0".repeat(16), "hex");
  header.writeUInt32BE(width, 16);
  header.writeUInt32BE(height, 20);
  return Buffer.concat([header, Buffer.from(content)]);
};
const imagesOf = (version: string): Record<string, { url: string; width: number; height: number }> =>
  JSON.parse(read(`${version}/images.json`)) as Record<string, { url: string; width: number; height: number }>;

beforeEach(() => {
  root = mkdtempSync(join(tmpdir(), "sylphie-site-"));
  repository = join(root, "repository");
  output = join(root, "versions");
  images = join(root, "images");
  mkdirSync(repository);
  git("init", "--quiet");
});

afterEach(() => {
  rmSync(root, { recursive: true, force: true });
});

describe("extractVersions", () => {
  it("extracts the files of each release tag", () => {
    write("wiki/Graphics.md", "# One");
    write("CHANGELOG.md", "first");
    commit("v1.0.0");
    write("wiki/Graphics.md", "# Two");
    write("wiki/prototypes/scene/Home.md", "# Scene showcase");
    write("CHANGELOG.md", "second");
    commit("v1.10.0");
    commit("v1.10.0-preview.1");
    commit("nightly");

    extractVersions({ repository, output, images });

    expect(names()).toEqual(["v1.10.0", "v1.0.0"]);
    expect(read("v1.0.0/wiki/Graphics.md")).toBe("# One");
    expect(read("v1.10.0/wiki/Graphics.md")).toBe("# Two");
    expect(read("CHANGELOG.md")).toBe("second");
    expect(JSON.parse(read("v1.10.0/files.json"))).toEqual([
      "CHANGELOG.md",
      "wiki/Graphics.md",
      "wiki/prototypes/scene/Home.md"
    ]);
  });

  it("ignores what is not in a tag, unless asked for the working tree", () => {
    write("wiki/Graphics.md", "# One");
    write("CHANGELOG.md", "first");
    commit("v1.0.0");
    write("wiki/Graphics.md", "# Changed");
    write("wiki/New.md", "# New");
    write("CHANGELOG.md", "changed");

    extractVersions({ repository, output, images });
    expect(names()).toEqual(["v1.0.0"]);
    expect(read("CHANGELOG.md")).toBe("first");

    extractVersions({ repository, output, images, workingTree: true });
    expect(names()).toEqual(["next", "v1.0.0"]);
    expect(read("next/wiki/New.md")).toBe("# New");
    expect(read("next/wiki/Graphics.md")).toBe("# Changed");
    expect(read("v1.0.0/wiki/Graphics.md")).toBe("# One");
    expect(read("CHANGELOG.md")).toBe("changed");
    expect(JSON.parse(read("next/files.json"))).toContain("wiki/New.md");
  });

  it("removes what an earlier run left behind", () => {
    write("wiki/Graphics.md", "# One");
    write("CHANGELOG.md", "first");
    commit("v1.0.0");
    extractVersions({ repository, output, images, workingTree: true });
    extractVersions({ repository, output, images });
    expect(existsSync(join(output, "next"))).toBe(false);
  });

  it("fails without release tags", () => {
    write("wiki/Graphics.md", "# One");
    commit();
    expect(() => extractVersions({ repository, output, images })).toThrow("fetch the tags");
  });

  it("fails for a release without a wiki", () => {
    write("CHANGELOG.md", "first");
    commit("v1.0.0");
    expect(() => extractVersions({ repository, output, images })).toThrow("v1.0.0 has no wiki/");
  });

  it("publishes an image once while it does not change", () => {
    write("wiki/Home.md", "# One");
    write("CHANGELOG.md", "first");
    write("wiki/prototypes/scene/scene.png", png(1280, 720));
    commit("v2026.12.0");
    write("wiki/Home.md", "# Two");
    commit("v2026.12.1");
    write("wiki/prototypes/scene/scene.png", png(640, 360, "changed"));
    commit("v2027.1.0");

    extractVersions({ repository, output, images });

    const [first, second, third] = ["v2026.12.0", "v2026.12.1", "v2027.1.0"].map(
      (version) => imagesOf(version)["wiki/prototypes/scene/scene.png"]
    );
    expect(first).toMatchObject({ width: 1280, height: 720 });
    expect(first?.url).toMatch(/^\/wiki\/scene-[\da-f]{10}\.png$/);
    expect(second).toEqual(first);
    expect(third).toMatchObject({ width: 640, height: 360 });
    expect(readdirSync(images).toSorted()).toEqual([first, third].map((image) => image?.url.slice(6)).toSorted());
  });

  it("removes the images that an earlier run left behind", () => {
    write("wiki/Home.md", "# One");
    write("CHANGELOG.md", "first");
    commit("v2026.12.0");
    write("wiki/new.png", png(1, 1));
    extractVersions({ repository, output, images, workingTree: true });
    expect(readdirSync(images)).toHaveLength(1);
    extractVersions({ repository, output, images });
    expect(readdirSync(images)).toEqual([]);
  });

  it("fails for a file that says it is a PNG and is not", () => {
    write("wiki/Home.md", "# One");
    write("CHANGELOG.md", "first");
    write("wiki/wrong.png", "something else, long enough to have a size");
    commit("v2026.12.0");
    expect(() => extractVersions({ repository, output, images })).toThrow("wiki/wrong.png of v2026.12.0 is not a PNG");
  });
});
