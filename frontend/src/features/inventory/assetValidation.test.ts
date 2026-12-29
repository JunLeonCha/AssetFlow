import { describe, expect, it } from 'vitest';
import { validateAsset, validateInventoryCode, type AssetFormValues } from './assetValidation';

const VALID: AssetFormValues = {
  inventoryCode: 'PC-0001',
  name: 'Ordinateur',
  category: '',
  serialNumber: '',
};

describe('validateInventoryCode', () => {
  it.each(['PC-0001', 'cam.02_A', 'A'])('accepte %s', (code) => {
    expect(validateInventoryCode(code)).toBeUndefined();
  });

  it.each(['', 'PC 0001', '-PC', 'PC/0001'])('refuse %j', (code) => {
    expect(validateInventoryCode(code)).toBeDefined();
  });

  it('refuse plus de 64 caractères', () => {
    expect(validateInventoryCode('A'.repeat(65))).toBe(
      "Le code d'inventaire ne doit pas dépasser 64 caractères.",
    );
  });
});

describe('validateAsset', () => {
  it('accepte un actif complet ou minimal', () => {
    expect(validateAsset(VALID)).toEqual({});
  });

  it('signale le nom manquant et les champs trop longs', () => {
    const errors = validateAsset({ ...VALID, name: '  ', category: 'c'.repeat(61) });

    expect(errors.name).toBe('Le nom est obligatoire.');
    expect(errors.category).toBe('La catégorie ne doit pas dépasser 60 caractères.');
  });
});
