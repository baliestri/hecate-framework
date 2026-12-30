import { describe, expect, it } from "vitest";
import { buildNavigation, checkNavigation, neighbors, pageInVersion, pageTitle } from "../src/lib/navigation.ts";

const page = (slug: string, title = slug): { slug: string; title: string } => ({ slug, title });

function declaredSlugs(): string[] {
  const missing = checkNavigation(new Map([["next", []]]));
  return missing.map((message) => message.split(" ")[0] ?? "");
}

describe("pageTitle", () => {
  it("reads the first heading without its marks", () => {
    expect(pageTitle("# The `Frame`\n\nText", "a")).toBe("The Frame");
  });

  it("fails for a page that does not start with one", () => {
    expect(() => pageTitle("Text\n\n# Late", "v1.0.0/graphics")).toThrow("v1.0.0/graphics does not start with a title");
  });
});

describe("buildNavigation", () => {
  it("keeps the declared order and leaves out what the version does not have", () => {
    const groups = buildNavigation([page("input"), page("core", "Core"), page("prototypes/scene"), page("")]);
    expect(groups.map((group) => group.label)).toEqual(["Foundations", "Showcases"]);
    expect(groups[0]?.items.map((item) => item.slug)).toEqual(["core", "input"]);
    expect(groups[0]?.items[0]).toMatchObject({ title: "Core" });
  });
});

describe("checkNavigation", () => {
  const all = declaredSlugs();

  it("accepts versions that have only some of the pages", () => {
    const versions = new Map([
      ["v1.0.0", ["", "graphics"]],
      ["next", all]
    ]);
    expect(checkNavigation(versions)).toEqual([]);
  });

  it("reports a page that is not declared", () => {
    expect(checkNavigation(new Map([["v1.0.0", [...all, "surprise"]]]))).toEqual([
      "v1.0.0/surprise is not in the navigation."
    ]);
  });

  it("reports a declared page that no version has, when the working tree is one of them", () => {
    const slugs = all.filter((slug) => slug !== "network");
    expect(checkNavigation(new Map([["next", slugs]]))).toEqual([
      "network is in the navigation, but no version has it."
    ]);
  });

  it("accepts a page that waits for its release", () => {
    expect(checkNavigation(new Map([["v1.0.0", all.filter((slug) => slug !== "network")]]))).toEqual([]);
  });
});

describe("neighbors", () => {
  const groups = buildNavigation([page("graphics"), page("ui"), page("network"), page("prototypes/scene")]);

  it("crosses groups and skips the pages that are not there", () => {
    expect(neighbors(groups, "network")).toMatchObject({
      previous: { slug: "ui" },
      next: { slug: "prototypes/scene" }
    });
    expect(neighbors(groups, "graphics").previous).toBeUndefined();
  });

  it("has none for a page that is not in the navigation", () => {
    expect(neighbors(groups, "")).toEqual({ previous: undefined, next: undefined });
  });
});

describe("pageInVersion", () => {
  it("keeps the page when the version has it, and goes to the index otherwise", () => {
    expect(pageInVersion("network", new Set(["", "network"]))).toBe("network");
    expect(pageInVersion("network", new Set(["", "graphics"]))).toBe("");
  });
});
