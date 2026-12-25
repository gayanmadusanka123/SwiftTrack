import wmsApi from './wmsApi'

function assertSpecifications(data) {
  if (!Array.isArray(data)) {
    throw new Error('The lens specifications endpoint returned an unexpected response.')
  }

  return data
}

export async function listLensSpecifications() {
  const { data } = await wmsApi.get('/lens-specifications')
  return assertSpecifications(data)
}

export async function createLensSpecifications(modelId, specifications) {
  const { data } = await wmsApi.post(
    `/lens-specifications/${modelId}`,
    specifications,
  )
  return data
}

export async function updateLensSpecifications(modelId, specifications) {
  const { data } = await wmsApi.put(
    `/lens-specifications/${modelId}`,
    specifications,
  )
  return data
}

export async function deleteLensSpecifications(modelId) {
  await wmsApi.delete(`/lens-specifications/${modelId}`)
}
