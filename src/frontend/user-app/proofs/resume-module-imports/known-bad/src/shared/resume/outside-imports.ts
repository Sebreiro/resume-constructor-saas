import ky from "ky";
import "@/api";
import "../ui";
import "./../ui";
import type { KyInstance } from "ky";

export type { Options } from "ky";

/**
 * The type of a package, named without an import at the top of the file.
 */
export type Hooks = import("ky").Hooks;

/**
 * Loads data by itself, so what it gives no longer follows from what it gets.
 *
 * @returns The client of the package.
 */
export const client = (): KyInstance => ky.create();

/**
 * Loads a package on demand.
 *
 * @returns The package.
 */
export const loadPackage = async (): Promise<unknown> => await import("ky");

/**
 * Loads a neighbour on demand, which the module has no need for.
 *
 * @returns The neighbour.
 */
export const loadNeighbour = async (): Promise<unknown> => await import("./outside-world");
