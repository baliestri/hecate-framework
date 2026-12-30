import { readFileSync } from "node:fs";
import { fileURLToPath } from "node:url";
import type { SatteriProcessorOptions } from "@astrojs/markdown-satteri";
import { type PublishedImage, resolveWikiImage, resolveWikiLink } from "../lib/routes.ts";

type MdastPlugin = NonNullable<SatteriProcessorOptions["mdastPlugins"]>[number];

const EXTRACTED_PAGE = /^(.*\/\.versions\/([^/]+))\/(wiki\/.+)$/;

interface ExtractedVersion {
  files: ReadonlySet<string>;
  images: Readonly<Record<string, PublishedImage>>;
}

const versions = new Map<string, ExtractedVersion>();

function readVersion(folder: string): ExtractedVersion {
  let version = versions.get(folder);
  if (!version) {
    version = {
      files: new Set(JSON.parse(readFileSync(`${folder}/files.json`, "utf8")) as string[]),
      images: JSON.parse(readFileSync(`${folder}/images.json`, "utf8")) as Record<string, PublishedImage>
    };
    versions.set(folder, version);
  }

  return version;
}

function locate(fileURL: URL | undefined): ExtractedVersion & { version: string; from: string } {
  const [, folder, version, from] = EXTRACTED_PAGE.exec(fileURL ? fileURLToPath(fileURL) : "") ?? [];
  if (!folder || !version || !from) {
    throw new Error(`${fileURL?.href ?? "A page without a file"} is not a page of an extracted version.`);
  }

  return { ...readVersion(folder), version, from };
}

/**
 * Adapts the pages of `wiki/` without changing their files: removes the title, which the layout shows, and converts
 * the links between files, and the images, into addresses of the same version.
 */
export const wikiPlugin: MdastPlugin = {
  name: "wiki",
  heading(node, context) {
    if (node.depth === 1 && context.parent(node).type === "root") {
      context.removeNode(node);
    }
  },
  link(node, context) {
    const url = resolveWikiLink({ url: node.url, ...locate(context.fileURL) });
    if (url) context.setField(node, "url", url);
  },
  image(node, context) {
    const image = resolveWikiImage({ url: node.url, ...locate(context.fileURL) });
    if (!image) return;

    const { url, width, height } = image;
    context.setField(node, "url", url);
    // With the size, the text below does not move when the image arrives.
    context.setField(node, "data", { hProperties: { width, height, loading: "lazy", decoding: "async" } });
  },
  definition(node, context) {
    const url = resolveWikiLink({ url: node.url, ...locate(context.fileURL) });
    if (url) context.setField(node, "url", url);
  }
};
