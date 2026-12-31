import { execFileSync } from "node:child_process";
import { createHash } from "node:crypto";
import { cpSync, existsSync, mkdirSync, readFileSync, rmSync, writeFileSync } from "node:fs";
import { basename, join } from "node:path";
import { fileURLToPath } from "node:url";
import { parseArgs } from "node:util";
import type { PublishedImage } from "../src/lib/routes.ts";
import { isReleaseTag, newestRelease, NEXT, sortVersions, type Version } from "../src/lib/versions.ts";

export interface ExtractOptions {
  repository: string;
  /** Deleted and created again. */
  output: string;
  /** The folder of the site for the images of the wiki, at `/wiki`. Deleted and created again. */
  images: string;
  /** Adds the files on disk as a version that was not released, and takes the changelog from them. */
  workingTree?: boolean;
}

const PNG_SIGNATURE = Buffer.from("89504e470d0a1a0a", "hex");

/** Reads the size of a PNG file, which is always in the same place. */
function pngSize(content: Buffer): { width: number; height: number } | undefined {
  return content.length >= 24 && content.subarray(0, PNG_SIGNATURE.length).equals(PNG_SIGNATURE)
    ? { width: content.readUInt32BE(16), height: content.readUInt32BE(20) }
    : undefined;
}

/** Writes the wiki of every release, the list of versions, and the newest changelog into a folder. */
export function extractVersions({ repository, output, images, workingTree = false }: ExtractOptions): Version[] {
  const git = (...args: string[]): string =>
    execFileSync("git", ["-C", repository, ...args], { encoding: "utf8", maxBuffer: 64 * 1024 * 1024 });
  const paths = (...args: string[]): string[] =>
    git(...args)
      .split("\0")
      .filter(Boolean)
      .toSorted();

  const tags = git("tag", "--list").split("\n").filter(isReleaseTag);
  if (tags.length === 0) {
    throw new Error(
      "There are no release tags. In a shallow clone, fetch the tags first: git fetch --tags --unshallow"
    );
  }

  for (const folder of [output, images]) {
    rmSync(folder, { recursive: true, force: true });
    mkdirSync(folder, { recursive: true });
  }

  const describeFiles = (version: string, files: string[]): void => {
    if (!files.some((file) => file.startsWith("wiki/"))) {
      throw new Error(`${version} has no wiki/.`);
    }

    mkdirSync(join(output, version), { recursive: true });
    writeFileSync(join(output, version, "files.json"), JSON.stringify(files));
  };

  // The name has a hash of the content, so versions with the same image share its file.
  const publishImages = (version: string, files: string[]): void => {
    const published: Record<string, PublishedImage> = {};
    for (const file of files.filter((candidate) => /^wiki\/.+\.png$/.test(candidate))) {
      const content = readFileSync(join(output, version, file));
      const size = pngSize(content);
      if (!size) {
        throw new Error(`${file} of ${version} is not a PNG.`);
      }

      const hash = createHash("sha256").update(content).digest("hex").slice(0, 10);
      const name = `${basename(file, ".png")}-${hash}.png`;
      writeFileSync(join(images, name), content);
      published[file] = { url: `/wiki/${name}`, ...size };
    }

    writeFileSync(join(output, version, "images.json"), JSON.stringify(published));
  };

  const versions: Version[] = [];
  for (const tag of tags) {
    const files = paths("ls-tree", "-r", "-z", "--name-only", tag);
    describeFiles(tag, files);
    const archive = join(output, `${tag}.tar`);
    git("archive", "--output", archive, tag, "wiki");
    execFileSync("tar", ["-xf", archive, "-C", join(output, tag)]);
    rmSync(archive);
    publishImages(tag, files);
    versions.push({ name: tag, date: git("log", "-1", "--format=%cs", tag).trim(), released: true });
  }

  if (workingTree) {
    const files = paths("ls-files", "-z", "--cached", "--others", "--exclude-standard").filter((file) =>
      existsSync(join(repository, file))
    );
    describeFiles(NEXT, files);
    cpSync(join(repository, "wiki"), join(output, NEXT, "wiki"), { recursive: true });
    publishImages(NEXT, files);
    versions.push({ name: NEXT, date: new Date().toISOString().slice(0, 10), released: false });
    cpSync(join(repository, "CHANGELOG.md"), join(output, "CHANGELOG.md"));
  } else {
    writeFileSync(join(output, "CHANGELOG.md"), git("show", `${newestRelease(versions).name}:CHANGELOG.md`));
  }

  const sorted = sortVersions(versions);
  writeFileSync(join(output, "versions.json"), `${JSON.stringify(sorted, undefined, 2)}\n`);
  return sorted;
}

if (import.meta.main) {
  const { values } = parseArgs({ options: { "working-tree": { type: "boolean", default: false } } });
  const versions = extractVersions({
    repository: fileURLToPath(new URL("../../", import.meta.url)),
    output: fileURLToPath(new URL("../.versions/", import.meta.url)),
    images: fileURLToPath(new URL("../public/wiki/", import.meta.url)),
    workingTree: values["working-tree"]
  });
  console.log(`Extracted ${versions.map((version) => version.name).join(", ")}.`);
}
