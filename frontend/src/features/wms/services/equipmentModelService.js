import wmsApi from './wmsApi'

export async function listEquipmentModels() {
  const { data } = await wmsApi.get('/equipment-models')

  if (!Array.isArray(data)) {
    throw new Error('The equipment models endpoint returned an unexpected response.')
  }

  return data
}

export async function createEquipmentModel(model) {
  const { data } = await wmsApi.post('/equipment-models', model)
  return data
}

export async function updateEquipmentModel(id, model) {
  const { data } = await wmsApi.put(`/equipment-models/${id}`, model)
  return data
}

export async function deactivateEquipmentModel(id) {
  const { data } = await wmsApi.delete(`/equipment-models/${id}`)
  return data
}
