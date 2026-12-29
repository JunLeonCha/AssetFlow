import { collectErrors, optionalText, requiredText, type FieldErrors } from '../../shared/validation';

const INVENTORY_CODE_PATTERN = /^[A-Za-z0-9][A-Za-z0-9._-]*$/;
const INVENTORY_CODE_MAX_LENGTH = 64;

export interface AssetFormValues {
  inventoryCode: string;
  name: string;
  category: string;
  serialNumber: string;
}

export function validateInventoryCode(value: string): string | undefined {
  const code = value.trim();
  if (code.length === 0) {
    return "Le code d'inventaire est obligatoire.";
  }

  if (code.length > INVENTORY_CODE_MAX_LENGTH) {
    return `Le code d'inventaire ne doit pas dépasser ${INVENTORY_CODE_MAX_LENGTH} caractères.`;
  }

  return INVENTORY_CODE_PATTERN.test(code)
    ? undefined
    : "Le code d'inventaire ne peut contenir que des lettres, des chiffres, des tirets, des points ou des tirets bas.";
}

export function validateAsset(values: AssetFormValues): FieldErrors {
  return collectErrors({
    inventoryCode: validateInventoryCode(values.inventoryCode),
    name: requiredText(values.name, 'Le nom', 160),
    category: optionalText(values.category, 'La catégorie', 60),
    serialNumber: optionalText(values.serialNumber, 'Le numéro de série', 128),
  });
}
