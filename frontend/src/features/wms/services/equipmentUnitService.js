import wmsApi from './wmsApi'

function ensureCollection(data) {
  if (!Array.isArray(data)) {
    throw new Error('The equipment units endpoint returned an unexpected response.')
  }

  return data
}

export async function listEquipmentUnits({ availableOnly = false } = {}) {
  const endpoint = availableOnly
    ? '/equipment-units/available'
    : '/equipment-units'
  const { data } = await wmsApi.get(endpoint)
  return ensureCollection(data)
}

export async function getEquipmentUnit(id) {
  const { data } = await wmsApi.get(`/equipment-units/${id}`)
  return data
}

export async function createEquipmentUnit(unit) {
  const { data } = await wmsApi.post('/equipment-units', unit)
  return data
}

export async function updateEquipmentUnit(id, unit) {
  const { data } = await wmsApi.put(`/equipment-units/${id}`, unit)
  return data
}

export async function deactivateEquipmentUnit(id) {
  await wmsApi.delete(`/equipment-units/${id}`)
}
