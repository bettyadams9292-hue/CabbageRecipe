/**
 * Which phone you've got, from what you're playing on: a mobile (a touch screen no wider than a phone's on its short
 * side) has the CaliPhone, a desktop or a tablet the CaliPhone Duo, the folding one. Decided once per run: turning
 * a phone sideways doesn't make it a Duo (it lays out wide, but it's still the CaliPhone, no fold).
 * The shop sells cases for your model, and Settings names it.
 */
export type PhoneModel = 'phone' | 'duo';

/** A phone-sized touch screen. `?model=phone|duo` forces one (screenshots, testing). */
export function detectModel(w: Pick<Window, 'matchMedia' | 'screen' | 'location'> = window): PhoneModel {
  const forced = new URLSearchParams(w.location?.search ?? '').get('model');
  if (forced === 'phone' || forced === 'duo') return forced;
  const coarse = w.matchMedia?.('(pointer: coarse)').matches ?? false;
  const short = Math.min(w.screen?.width ?? 1920, w.screen?.height ?? 1080);
  return coarse && short < 600 ? 'phone' : 'duo';
}

let cached: PhoneModel | null = null;
export function phoneModel(): PhoneModel {
  return (cached ??= typeof window === 'undefined' ? 'duo' : detectModel());
}

export const MODEL_NAME: Record<PhoneModel, string> = { phone: 'CaliPhone', duo: 'CaliPhone Duo' };
export const modelName = (): string => MODEL_NAME[phoneModel()];
