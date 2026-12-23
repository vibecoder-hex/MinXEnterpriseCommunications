export enum HttpStatusCode {
    Created = 201,
    BadRequest = 400,
    Unauthorized = 401,
    NotFound = 404,
    Conflict = 409,
}

export class HttpError extends Error {
    constructor(
        message: string,
        readonly status: number | undefined,
        readonly data: unknown,
    ) {
        super(message)
        this.name = 'HttpError'
    }
}
