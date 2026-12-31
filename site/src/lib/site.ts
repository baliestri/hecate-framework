/** What several pages of the site link to or repeat. */
export const SITE = {
  name: "Sylphie",
  description: "A modular .NET framework for isometric games entirely in 3D, on SDL3 and Direct3D 12.",
  repository: "https://github.com/baliestri/sylphie-framework",
  entities: "https://roxy.baliestri.dev"
} as const;

const LONG_DATE = new Intl.DateTimeFormat("en-US", { dateStyle: "long", timeZone: "UTC" });

/** Writes a date such as `2026-12-23` as `December 23, 2026`. */
export function longDate(date: string): string {
  return LONG_DATE.format(new Date(`${date}T00:00:00Z`));
}
