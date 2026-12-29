/** Lit un message transmis par navigate(..., { state: { message } }). Renvoie undefined si absent. */
export function readStateMessage(state: unknown): string | undefined {
  if (
    typeof state === 'object' &&
    state !== null &&
    'message' in state &&
    typeof state.message === 'string'
  ) {
    return state.message;
  }

  return undefined;
}
