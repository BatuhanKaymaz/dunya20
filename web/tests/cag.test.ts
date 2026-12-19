import { expect, test } from "vitest";
import { cagBul } from "@/lib/cag";

test("oyun başlamadan ve tek keşifle Yontma Taş", () => {
  expect(cagBul(undefined)).toBe("yontma");
  expect(cagBul(["tarim"])).toBe("yontma");
});
test("tarım ve evcilleştirme birlikte Cilalı Taş", () => {
  expect(cagBul(["comlek", "tarim", "evcil"])).toBe("cilali");
});
test("yalnızca bilinen çağlar önizlenir", () => {
  expect(cagBul([], "demir")).toBe("demir");
  expect(cagBul([], "uzay")).toBe("yontma");
});
