import { posix } from "node:path";
import { SITE } from "./site.ts";

/**
 * Links of released pages to headings that do not exist, by version. A tag never changes, so they are corrected here.
 * In the branch, correct the page instead.
 */
const CORRECTED_LINKS: Readonly<Record<string, Readonly<Record<string, string>>>> = {
  "v2026.12.0": { "wiki/prototypes/scene/Home.md#the-model": "#the-models" }
};
const EXTERNAL = /^[a-z][a-z\d+.-]*:/i;

export interface WikiLink {
  /** The address as it is written in the page. */
  url: string;
  /** The page that contains the link, from the root of the repository. */
  from: string;
  /** The version the page belongs to. */
  version: string;
  /** Every file of that version, from the root of the repository. */
  files: ReadonlySet<string>;
}

/** The branch or tag on GitHub that has the files of a version. */
export function sourceRef(version: string): string {
  return version.startsWith("v") ? version : "develop";
}

export function sourceUrl(path: string, version: string, kind: "blob" | "tree" = "blob"): string {
  return `${SITE.repository}/${kind}/${sourceRef(version)}/${path}`;
}

/**
 * Turns a path inside `wiki/` into the last part of its address. `Home.md` is the page of its folder, and the one of
 * `wiki/` is the index of the version.
 */
export function pageSlug(path: string): string {
  return path
    .replace(/\.md$/, "")
    .toLowerCase()
    .replace(/(^|\/)home$/, "");
}

/** The address of a page. Without a version, it is the one of the newest release. */
export function docPath(slug: string, version?: string): string {
  return ["/docs", version, slug].filter(Boolean).join("/");
}

/**
 * Converts a link between files of the repository. Returns nothing for links that are already right: external ones
 * and anchors of the same page.
 */
export function resolveWikiLink({ url, from, version, files }: WikiLink): string | undefined {
  if (url.startsWith("#") || EXTERNAL.test(url)) {
    return undefined;
  }

  const [path = "", ...anchor] = url.split("#");
  const target = posix.normalize(posix.join(posix.dirname(from), decodeURI(path))).replace(/\/$/, "");
  const heading = anchor.length > 0 ? `#${anchor.join("#")}` : "";
  const suffix = CORRECTED_LINKS[version]?.[target + heading] ?? heading;
  if (files.has(target)) {
    return target.startsWith("wiki/") && target.endsWith(".md")
      ? docPath(pageSlug(target.slice("wiki/".length)), version) + suffix
      : sourceUrl(target, version) + suffix;
  }

  if ([...files].some((file) => file.startsWith(`${target}/`))) {
    return sourceUrl(target, version, "tree") + suffix;
  }

  throw new Error(`${from} of ${version} links to ${url}, which does not exist.`);
}

/** An image of the wiki, as `scripts/extract-versions.ts` published it. */
export interface PublishedImage {
  url: string;
  width: number;
  height: number;
}

export interface WikiImage {
  /** The address as it is written in the page. */
  url: string;
  /** The page that shows the image, from the root of the repository. */
  from: string;
  /** The version the page belongs to. */
  version: string;
  /** Every image of that version, by its path from the root of the repository. */
  images: Readonly<Record<string, PublishedImage>>;
}

/** Finds the published file of an image. Returns nothing for external ones. */
export function resolveWikiImage({ url, from, version, images }: WikiImage): PublishedImage | undefined {
  if (EXTERNAL.test(url)) {
    return undefined;
  }

  const image = images[posix.normalize(posix.join(posix.dirname(from), decodeURI(url)))];
  if (!image) {
    throw new Error(`${from} of ${version} shows ${url}, which does not exist.`);
  }

  return image;
}

/** Makes the links of a rendered page of `version` point to the addresses without a version. */
export function toNewestLinks(html: string, version: string): string {
  return html.replaceAll(new RegExp(`(href=")/docs/${RegExp.escape(version)}(?=[/#"])`, "g"), "$1/docs");
}
