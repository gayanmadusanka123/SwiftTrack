import wmsApi from './wmsApi'

export async function listCategories() {
  const { data } = await wmsApi.get('/categories')

  if (!Array.isArray(data)) {
    throw new Error('The categories endpoint returned an unexpected response.')
  }

  return data
}

export async function createCategory(category) {
  const { data } = await wmsApi.post('/categories', category)
  return data
}
