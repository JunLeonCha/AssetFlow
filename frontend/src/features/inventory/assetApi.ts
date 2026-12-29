import { apiFetch } from '../../shared/api/client';
import { buildQuery } from '../../shared/api/query';
import type { Asset, AssetStatus, Page } from '../../shared/api/types';

export interface AssetFormBody {
  inventoryCode: string;
  name: string;
  category: string;
  serialNumber: string;
}

export interface AssetListQuery {
  search?: string;
  status?: AssetStatus | '';
  category?: string;
  page: number;
  pageSize: number;
}

/** Une chaîne vide efface la catégorie ou le numéro de série : l'API traite « vide » comme « absent ». */
export const assetApi = {
  list: (query: AssetListQuery, signal?: AbortSignal) =>
    apiFetch<Page<Asset>>(`/assets${buildQuery(query)}`, { signal }),

  get: (assetId: string, signal?: AbortSignal) => apiFetch<Asset>(`/assets/${assetId}`, { signal }),

  create: (body: AssetFormBody) => apiFetch<Asset>('/assets', { method: 'POST', body }),

  update: (assetId: string, body: AssetFormBody) =>
    apiFetch<Asset>(`/assets/${assetId}`, { method: 'PATCH', body }),

  archive: (assetId: string) => apiFetch<Asset>(`/assets/${assetId}/archive`, { method: 'POST' }),
};
