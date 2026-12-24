# Turns on "Increased Memory Limit" for the app's identifier at Apple, if it's off, so the signing profile can carry it.
# Usage: ruby enable_memory_limit.rb <bundle id>, with KEY, ISSUER and ASC_KEY_PATH set.
require "openssl"
require "json"
require "net/http"
require "base64"

def b64(s) = Base64.urlsafe_encode64(s, padding: false)

key = OpenSSL::PKey.read(File.read(ENV.fetch("ASC_KEY_PATH")))
now = Time.now.to_i
head = b64({ alg: "ES256", kid: ENV.fetch("KEY"), typ: "JWT" }.to_json)
body = b64({ iss: ENV.fetch("ISSUER"), iat: now, exp: now + 600, aud: "appstoreconnect-v1" }.to_json)
der = key.sign(OpenSSL::Digest.new("SHA256"), "#{head}.#{body}")
raw = OpenSSL::ASN1.decode(der).value.map { |v| [v.value.to_s(16).rjust(64, "0")].pack("H*") }.join
TOKEN = "#{head}.#{body}.#{b64(raw)}"

def call(kind, path, data = nil)
  uri = URI("https://api.appstoreconnect.apple.com#{path}")
  req = kind.new(uri, "Authorization" => "Bearer #{TOKEN}", "Content-Type" => "application/json")
  req.body = data.to_json if data
  res = Net::HTTP.start(uri.host, uri.port, use_ssl: true) { |h| h.request(req) }
  [res.code.to_i, (JSON.parse(res.body) rescue {})]
end

bundle = ARGV.fetch(0)
code, found = call(Net::HTTP::Get, "/v1/bundleIds?filter%5Bidentifier%5D=#{bundle}&limit=50")
id = (found["data"] || []).find { |b| b["attributes"]["identifier"] == bundle }&.fetch("id")
unless id
  puts "::warning::Could not look up #{bundle} (#{code}); the signing step can still turn it on"
  exit
end

_, have = call(Net::HTTP::Get, "/v1/bundleIds/#{id}/bundleIdCapabilities")
names = (have["data"] || []).map { |c| c["attributes"]["capabilityType"] }
puts "Capabilities now: #{names.join(", ")}"
exit if names.include?("INCREASED_MEMORY_LIMIT")

code, made = call(Net::HTTP::Post, "/v1/bundleIdCapabilities", {
  data: { type: "bundleIdCapabilities", attributes: { capabilityType: "INCREASED_MEMORY_LIMIT" },
          relationships: { bundleId: { data: { type: "bundleIds", id: id } } } }
})
puts "Turning on the higher memory limit: #{code} #{(made["errors"] || []).map { |e| e["detail"] }.join("; ")}"
